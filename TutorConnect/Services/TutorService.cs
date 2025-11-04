using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TutorConnect.Models;
using static TutorConnect.Models.TutorProfile;

namespace TutorConnect.Services
{
    public class TutorService
    {
        private readonly FirestoreDb _firestoreDb;

        public TutorService(FirestoreDb firestoreDb)
        {
            _firestoreDb = firestoreDb;
        }

        #region TutorProfile Methods

        // Get tutor profile by UserId
        public async Task<TutorProfile?> GetTutorProfileAsync(string userId)
        {
            var snapshot = await _firestoreDb.Collection("TutorProfiles")
                .WhereEqualTo("UserId", userId).GetSnapshotAsync();

            if (snapshot.Count == 0)
                return null;

            return snapshot.Documents[0].ConvertTo<TutorProfile>();
        }

        // Add or update tutor profile
        public async Task AddOrUpdateTutorProfileAsync(TutorProfile profile)
        {
            var collection = _firestoreDb.Collection("TutorProfiles");

            var snapshot = await collection.WhereEqualTo("UserId", profile.UserId).GetSnapshotAsync();
            if (snapshot.Count == 0)
            {
                await collection.AddAsync(profile); // Add new
            }
            else
            {
                var docRef = snapshot.Documents[0].Reference;
                await docRef.SetAsync(profile); // Overwrite existing
            }
        }

        #endregion

        #region Weekly Availability Methods

        // Get weekly availability dictionary (day -> list of TimeSlots)
        public async Task<Dictionary<string, List<TimeSlot>>> GetAvailableAsync(string userId)
        {
            var profile = await GetTutorProfileAsync(userId);

            if (profile?.WeeklyAvailability != null && profile.WeeklyAvailability.Count > 0)
                return profile.WeeklyAvailability;

            // Default structure if none exists
            return new Dictionary<string, List<TimeSlot>>()
            {
                { "Monday", GenerateDefaultTimeSlots() },
                { "Tuesday", GenerateDefaultTimeSlots() },
                { "Wednesday", GenerateDefaultTimeSlots() },
                { "Thursday", GenerateDefaultTimeSlots() },
                { "Friday", GenerateDefaultTimeSlots() },
                { "Saturday", GenerateDefaultTimeSlots() },
                { "Sunday", GenerateDefaultTimeSlots() }
            };
        }

        public async Task SaveAvailableyAsync(string userId, Dictionary<string, List<TimeSlot>> availability)
        {
            var profile = await GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };

            foreach (var daySlots in availability.Values)
            {
                foreach (var slot in daySlots)
                {
                    if (!slot.IsGroup)
                    {
                        slot.MaxStudents = 1;
                        slot.GroupPricePerHour = 0;
                        slot.OneOnOnePricePerHour = profile.OneOnOneHourlyRate; // auto-fill
                    }
                    else
                    {
                        if (slot.MaxStudents < 1) slot.MaxStudents = 10;
                        if (slot.GroupPricePerHour <= 0) slot.GroupPricePerHour = 0;
                        slot.OneOnOnePricePerHour = 0;
                    }
                }
            }

            profile.WeeklyAvailability = availability;
            await AddOrUpdateTutorProfileAsync(profile);
        }


        // Helper: generate empty 8am-5pm TimeSlots
        private List<TimeSlot> GenerateDefaultTimeSlots()
        {
            var slots = new List<TimeSlot>();
            for (int hour = 8; hour <= 17; hour++)
            {
                slots.Add(new TimeSlot
                {
                    Hour = hour,
                    IsAvailable = false,
                    IsGroup = false,
                    MaxStudents = 1,
                    GroupPricePerHour = 0
                });
            }
            return slots;
        }

        // Merge TimeSlots into MergedSessions for easier front-end display
        public Dictionary<string, List<MergedSession>> MergeAvailability(Dictionary<string, List<TimeSlot>> weeklyAvailability)
        {
            var merged = new Dictionary<string, List<MergedSession>>();

            foreach (var dayKvp in weeklyAvailability)
            {
                var day = dayKvp.Key;
                var slots = dayKvp.Value
                    .Where(s => s.IsAvailable || s.IsGroup)  // Only available or group slots
                    .OrderBy(s => s.Hour)
                    .ToList();

                var mergedList = new List<MergedSession>();
                int i = 0;

                while (i < slots.Count)
                {
                    var current = slots[i];
                    int startHour = current.Hour;
                    int endHour = startHour + 1;

                    if (current.IsGroup)
                    {
                        // Merge consecutive group slots
                        int j = i + 1;
                        while (j < slots.Count && slots[j].IsGroup && slots[j].Hour == endHour)
                        {
                            endHour++;
                            j++;
                        }

                        mergedList.Add(new MergedSession
                        {
                            TutorId = "", 
                            Day = day,
                            StartHour = startHour,
                            EndHour = endHour,
                            IsGroup = true,
                            GroupPricePerHour = current.GroupPricePerHour > 0 ? current.GroupPricePerHour : current.GroupHourlyRate,
                            HourlyRate = current.GroupPricePerHour > 0 ? current.GroupPricePerHour : current.GroupHourlyRate,
                            MaxStudents = current.MaxStudents,
                            RegisteredStudents = 0
                        });

                        i = j; // skip merged slots
                    }
                    else
                    {
                        // One-on-one: treat each slot separately
                        mergedList.Add(new MergedSession
                        {
                            TutorId = "",
                            Day = day,
                            StartHour = startHour,
                            EndHour = endHour,
                            IsGroup = false,
                            HourlyRate = current.OneOnOnePricePerHour > 0 ? current.OneOnOnePricePerHour : current.GroupHourlyRate,
                            MaxStudents = 1,
                            RegisteredStudents = 0
                        });

                        i++;
                    }
                }

                if (mergedList.Count > 0)
                    merged[day] = mergedList;
            }

            return merged;
        }


        public async Task<List<MergedSession>> GetSessionsForDateAsync(string tutorId, string day, DateTime date)
        {
            // Get merged weekly availability
            var profile = await GetTutorProfileAsync(tutorId);
            if (profile == null || !profile.WeeklyAvailability.ContainsKey(day)) return new List<MergedSession>();

            var mergedSessions = MergeAvailability(profile.WeeklyAvailability)[day];

            // Get bookings for this tutor on the date
            var bookingsSnapshot = await _firestoreDb.Collection("Bookings")
                .WhereEqualTo("TutorId", tutorId)
                .WhereEqualTo("BookingDate", date.Date)
                .GetSnapshotAsync();

            var bookings = bookingsSnapshot.Documents.Select(d => d.ConvertTo<Booking>()).ToList();

            // Update MaxStudents based on bookings
            foreach (var session in mergedSessions)
            {
                if (!session.IsGroup) continue; // only group sessions have spots

                int bookedCount = bookings.Count(b => b.Hour >= session.StartHour && b.Hour < session.EndHour && b.IsGroup);
                session.MaxStudents = Math.Max(session.MaxStudents - bookedCount, 0); // can't be negative
            }

            return mergedSessions;
        }


        #endregion

        #region Other Tutor Methods

        // Toggle availability flag
        public async Task ToggleAvailabilityAsync(string userId)
        {
            var profile = await GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };
            profile.IsAvailable = !profile.IsAvailable;

            await AddOrUpdateTutorProfileAsync(profile);
        }

        // Update description
        public async Task UpdateDescriptionAsync(string userId, string description)
        {
            var profile = await GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };
            profile.Description = description;
            await AddOrUpdateTutorProfileAsync(profile);
        }


        // Add rating
        public async Task AddRatingAsync(string userId, int rating)
        {
            var profile = await GetTutorProfileAsync(userId) ?? new TutorProfile { UserId = userId };
            if (profile.Ratings == null) profile.Ratings = new List<int>();
            profile.Ratings.Add(rating);
            profile.AverageRating = profile.Ratings.Count > 0 ? profile.Ratings.Average() : 0;
            await AddOrUpdateTutorProfileAsync(profile);
        }

        // Upload profile image directly to Firestore as Base64
        public async Task UpdateProfileImageAsync(string userId, string base64)
        {
            var collection = _firestoreDb.Collection("TutorProfiles");
            var snapshot = await collection.WhereEqualTo("UserId", userId).GetSnapshotAsync();

            if (snapshot.Count == 0)
            {
                var newProfile = new TutorProfile
                {
                    UserId = userId,
                    ProfileImageBase64 = base64
                };
                await collection.AddAsync(newProfile);
            }
            else
            {
                var docRef = snapshot.Documents[0].Reference;
                await docRef.UpdateAsync("ProfileImageBase64", base64);
            }
        }

        #endregion


        // Get weekly availability dictionary (day -> list of TimeSlots) for student
        public async Task<Dictionary<string, List<TimeSlot>>> GetAvailableSlotsForStudentAsync(string tutorId)
        {
            var profile = await GetTutorProfileAsync(tutorId);
            if (profile == null || profile.WeeklyAvailability == null)
                return new Dictionary<string, List<TimeSlot>>();

            var filtered = new Dictionary<string, List<TimeSlot>>();

            foreach (var kvp in profile.WeeklyAvailability)
            {
                var day = kvp.Key;

                // Only slots that tutor marked as available
                var slots = kvp.Value
                    .Where(s => s.IsAvailable)
                    .OrderBy(s => s.Hour)
                    .ToList();

                if (slots.Count > 0)
                    filtered[day] = slots;
            }

            return filtered;
        }

        // Get available slots for a specific date, removing booked hours
        public async Task<List<TimeSlot>> GetAvailableForDateAsync(string tutorId, DateTime date)
        {
            var profile = await GetTutorProfileAsync(tutorId);
            if (profile == null) return new List<TimeSlot>();

            string dayOfWeek = date.DayOfWeek.ToString();
            if (!profile.WeeklyAvailability.ContainsKey(dayOfWeek))
                return new List<TimeSlot>();

            var templateSlots = profile.WeeklyAvailability[dayOfWeek]
                .Where(s => s.IsAvailable) // Only tutor-selected slots
                .ToList();

            // Get bookings for this tutor on the selected date
            var bookingsSnapshot = await _firestoreDb.Collection("Bookings")
                .WhereEqualTo("TutorId", tutorId)
                .WhereEqualTo("BookingDate", date.Date)
                .GetSnapshotAsync();

            var bookedHours = bookingsSnapshot.Documents
                .Select(d => d.ConvertTo<Booking>().Hour)
                .ToHashSet();

            // Return only slots that are still free
            var availableSlots = templateSlots
                .Where(slot => !bookedHours.Contains(slot.Hour))
                .Select(slot => new TimeSlot
                {
                    Hour = slot.Hour,
                    IsAvailable = true,
                    IsGroup = slot.IsGroup,
                    MaxStudents = slot.MaxStudents,
                    OneOnOnePricePerHour = slot.OneOnOnePricePerHour,
                    GroupPricePerHour = slot.GroupPricePerHour
                })
                .ToList();

            return availableSlots;
        }


    }
}

//Google (2025)
//Google Cloud Documentation.
//Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Cloud.Firestore/latest (Accessed: 30 September 2025).‌
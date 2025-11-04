using System.Collections.Generic;
using System.Linq;
using TutorConnect.Models;

namespace TutorConnect.Helpers
{
    public static class TimeSlotExtensions
    {
        public static List<MergedSession> MergeConsecutiveGroups(List<TimeSlot> slots, TutorProfile tutorProfile)
        {
            var merged = new List<MergedSession>();
            var ordered = slots.Where(s => s.IsAvailable).OrderBy(s => s.Hour).ToList();
            MergedSession current = null;

            foreach (var slot in ordered)
            {
                if (slot.IsGroup)
                {
                    if (current != null && current.IsGroup && slot.Hour == current.EndHour
                        && slot.MaxStudents == current.MaxStudents
                        && slot.GroupPricePerHour == current.GroupPricePerHour)
                    {
                        // Extend current group session
                        current.EndHour = slot.Hour + 1;
                    }
                    else
                    {
                        // Start new group session
                        current = new MergedSession
                        {
                            TutorId = tutorProfile.UserId,
                            StartHour = slot.Hour,
                            EndHour = slot.Hour + 1,
                            IsGroup = true,
                            MaxStudents = slot.MaxStudents,
                            GroupPricePerHour = slot.GroupPricePerHour,
                            HourlyRate = slot.GroupPricePerHour,
                            RegisteredStudents = 0
                        };
                        merged.Add(current);
                    }
                }
                else
                {
                    // Individual one-on-one session
                    merged.Add(new MergedSession
                    {
                        TutorId = tutorProfile.UserId,
                        StartHour = slot.Hour,
                        EndHour = slot.Hour + 1,
                        IsGroup = false,
                        MaxStudents = 1,
                        HourlyRate = slot.OneOnOnePricePerHour > 0
                                     ? slot.OneOnOnePricePerHour
                                     : tutorProfile.OneOnOneHourlyRate,
                        RegisteredStudents = 0
                    });
                    current = null;
                }
            }

            return merged;
        }
    }
}

//BillWagner (2023).
//Language Integrated Query (LINQ) in C#
//Available at: https://learn.microsoft.com/en-us/dotnet/csharp/linq/. (Accessed: 30 September 2025).‌

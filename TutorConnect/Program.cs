using TutorConnect.Services;
using Microsoft.AspNetCore.Http;
using Google.Cloud.Firestore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register FirebaseService as singleton
builder.Services.AddSingleton<FirebaseService>();
builder.Services.AddSingleton<StudentService>();
builder.Services.AddSingleton<ChatService>();
builder.Services.AddSingleton<AdminService>();

// Expose FirestoreDb from FirebaseService for TutorService
builder.Services.AddSingleton(sp =>
{
    var firebaseService = sp.GetRequiredService<FirebaseService>();
    return firebaseService.FirestoreDb;
});

// Register TutorService (scoped is fine for controllers)
builder.Services.AddScoped<TutorService>();

// Register IHttpContextAccessor for accessing session in views
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

// Add session support
builder.Services.AddDistributedMemoryCache(); // in-memory cache for session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // session timeout
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Use session before authorization
app.UseSession();

app.UseAuthorization();

// Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

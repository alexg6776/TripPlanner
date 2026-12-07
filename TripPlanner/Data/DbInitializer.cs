using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Models;

namespace TripPlanner.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Seed roles
            string[] roles = [AppRoles.Admin, AppRoles.Member];
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Seed admin and demo member accounts
            var admin = await EnsureUserAsync(userManager, "admin@tripplanner.ro", "Admin123!", AppRoles.Admin);
            var andrei = await EnsureUserAsync(userManager, "andrei@tripplanner.ro", "Member123!", AppRoles.Member);
            var maria = await EnsureUserAsync(userManager, "maria@tripplanner.ro", "Member123!", AppRoles.Member);
            var elena = await EnsureUserAsync(userManager, "elena@tripplanner.ro", "Member123!", AppRoles.Member);

            // 3. Seed realistic trips, participants, and activities (if database has no trips yet)
            if (!await context.Trips.AnyAsync())
            {
                var today = DateTime.Today;

                var romaTrip = new Trip
                {
                    Title = "City break la Roma",
                    Destination = "Roma, Italia",
                    Description = "Patru zile de explorare a obiectivelor istorice, muzeelor și gastronomiei locale.",
                    StartDate = today.AddDays(14),
                    EndDate = today.AddDays(18),
                    OrganizerId = andrei.Id
                };

                var bucegiTrip = new Trip
                {
                    Title = "Excursie în Munții Bucegi",
                    Destination = "Bușteni, România",
                    Description = "Drumeție de weekend pe platoul Bucegi cu cazare la cabană.",
                    StartDate = today.AddDays(7),
                    EndDate = today.AddDays(9),
                    OrganizerId = maria.Id
                };

                var maramuresTrip = new Trip
                {
                    Title = "Tabără foto în Maramureș",
                    Destination = "Sighetu Marmației, România",
                    Description = "Tur al bisericilor de lemn, Mocănița și ateliere tradiționale.",
                    StartDate = today.AddDays(30),
                    EndDate = today.AddDays(34),
                    OrganizerId = elena.Id
                };

                context.Trips.AddRange(romaTrip, bucegiTrip, maramuresTrip);
                await context.SaveChangesAsync();

                var participants = new List<TripParticipant>
                {
                    new() { TripId = romaTrip.Id, UserId = andrei.Id },
                    new() { TripId = romaTrip.Id, UserId = maria.Id },
                    new() { TripId = romaTrip.Id, UserId = elena.Id },
                    new() { TripId = bucegiTrip.Id, UserId = maria.Id },
                    new() { TripId = bucegiTrip.Id, UserId = andrei.Id },
                    new() { TripId = maramuresTrip.Id, UserId = elena.Id },
                    new() { TripId = maramuresTrip.Id, UserId = maria.Id },
                    new() { TripId = maramuresTrip.Id, UserId = andrei.Id }
                };

                context.TripParticipants.AddRange(participants);

                var activities = new List<Activity>
                {
                    new()
                    {
                        Title = "Rezervarea cazării",
                        Description = "Rezervare apartament aproape de gara Termini pentru 4 nopți.",
                        Status = ActivityStatus.Completed,
                        StartDate = today.AddDays(1).AddHours(10),
                        EndDate = today.AddDays(3).AddHours(18),
                        TripId = romaTrip.Id,
                        AssignedUserId = andrei.Id
                    },
                    new()
                    {
                        Title = "Cumpărarea biletelor de avion",
                        Description = "Bilete dus-întors București - Roma Fiumicino cu bagaj de mână.",
                        Status = ActivityStatus.InProgress,
                        StartDate = today.AddDays(2).AddHours(9),
                        EndDate = today.AddDays(5).AddHours(20),
                        TripId = romaTrip.Id,
                        AssignedUserId = maria.Id
                    },
                    new()
                    {
                        Title = "Vizită la Colosseum și Forumul Roman",
                        Description = "Achiziționare bilete online cu acces prioritar pentru grup.",
                        Status = ActivityStatus.Todo,
                        StartDate = today.AddDays(15).AddHours(9),
                        EndDate = today.AddDays(15).AddHours(13),
                        TripId = romaTrip.Id,
                        AssignedUserId = null
                    },
                    new()
                    {
                        Title = "Verificare echipament și prognoză meteo",
                        Description = "Confirmare bocanci, pelerine și starea traseului montan.",
                        Status = ActivityStatus.Completed,
                        StartDate = today.AddDays(1).AddHours(12),
                        EndDate = today.AddDays(4).AddHours(18),
                        TripId = bucegiTrip.Id,
                        AssignedUserId = maria.Id
                    },
                    new()
                    {
                        Title = "Rezervare cabană",
                        Description = "Confirmare locuri pentru sâmbătă noapte și mic dejun.",
                        Status = ActivityStatus.Todo,
                        StartDate = today.AddDays(3).AddHours(10),
                        EndDate = today.AddDays(6).AddHours(16),
                        TripId = bucegiTrip.Id,
                        AssignedUserId = andrei.Id
                    },
                    new()
                    {
                        Title = "Stabilire traseu și bilete Mocănița",
                        Description = "Rezervare locuri la Mocănița de pe Valea Vaserului.",
                        Status = ActivityStatus.InProgress,
                        StartDate = today.AddDays(10).AddHours(9),
                        EndDate = today.AddDays(20).AddHours(17),
                        TripId = maramuresTrip.Id,
                        AssignedUserId = elena.Id
                    }
                };

                context.Activities.AddRange(activities);
                await context.SaveChangesAsync();
            }

            // 4. Seed realistic comments on activities (idempotent, works on both new and existing databases)
            if (!await context.Comments.AnyAsync())
            {
                var existingActivities = await context.Activities.ToListAsync();
                Activity? FindActivity(string title) =>
                    existingActivities.FirstOrDefault(a => a.Title == title);

                var now = DateTime.UtcNow;
                var comments = new List<Comment>();

                var cazareRoma = FindActivity("Rezervarea cazării");
                if (cazareRoma is not null)
                {
                    comments.Add(new Comment
                    {
                        ActivityId = cazareRoma.Id,
                        UserId = andrei.Id,
                        Content = "Am confirmat apartamentul de lângă gara Termini, check-in după ora 15:00.",
                        CreatedAt = now.AddDays(-3)
                    });
                    comments.Add(new Comment
                    {
                        ActivityId = cazareRoma.Id,
                        UserId = maria.Id,
                        Content = "Super, am salvat adresa și codul de acces. Mulțumim, Andrei!",
                        CreatedAt = now.AddDays(-2).AddHours(-4)
                    });
                }

                var bileteAvion = FindActivity("Cumpărarea biletelor de avion");
                if (bileteAvion is not null)
                {
                    comments.Add(new Comment
                    {
                        ActivityId = bileteAvion.Id,
                        UserId = maria.Id,
                        Content = "Am găsit zbor direct de dimineață la un preț foarte bun. Confirmăm bagajul de mână de 10 kg?",
                        CreatedAt = now.AddDays(-2)
                    });
                    comments.Add(new Comment
                    {
                        ActivityId = bileteAvion.Id,
                        UserId = elena.Id,
                        Content = "Da, pentru 4 zile ne ajunge bagajul de mână. Sunt de acord cu zborul de dimineață.",
                        CreatedAt = now.AddDays(-1).AddHours(-6)
                    });
                    comments.Add(new Comment
                    {
                        ActivityId = bileteAvion.Id,
                        UserId = andrei.Id,
                        Content = "Perfect și pentru mine, poți să le rezervi.",
                        CreatedAt = now.AddHours(-18)
                    });
                }

                var colosseum = FindActivity("Vizită la Colosseum și Forumul Roman");
                if (colosseum is not null)
                {
                    comments.Add(new Comment
                    {
                        ActivityId = colosseum.Id,
                        UserId = elena.Id,
                        Content = "Propun să luăm biletele combinate cu arena, se epuizează repede online.",
                        CreatedAt = now.AddHours(-12)
                    });
                }

                var cabanaBucegi = FindActivity("Rezervare cabană");
                if (cabanaBucegi is not null)
                {
                    comments.Add(new Comment
                    {
                        ActivityId = cabanaBucegi.Id,
                        UserId = andrei.Id,
                        Content = "Am sunat la cabană, mai au o cameră de 4 locuri liberă pentru sâmbătă noapte.",
                        CreatedAt = now.AddDays(-2)
                    });
                    comments.Add(new Comment
                    {
                        ActivityId = cabanaBucegi.Id,
                        UserId = maria.Id,
                        Content = "Rezerv-o te rog, includem și micul dejun pentru duminică dimineață.",
                        CreatedAt = now.AddDays(-1)
                    });
                }

                var mocanita = FindActivity("Stabilire traseu și bilete Mocănița");
                if (mocanita is not null)
                {
                    comments.Add(new Comment
                    {
                        ActivityId = mocanita.Id,
                        UserId = elena.Id,
                        Content = "Am verificat programul Mocăniței: plecarea este la ora 09:00, trebuie să fim în gară cu 30 min înainte.",
                        CreatedAt = now.AddDays(-1)
                    });
                    comments.Add(new Comment
                    {
                        ActivityId = mocanita.Id,
                        UserId = maria.Id,
                        Content = "Notat! Putem opri și la Mănăstirea Bârsana pe drumul de întoarcere.",
                        CreatedAt = now.AddHours(-6)
                    });
                }

                if (comments.Count > 0)
                {
                    context.Comments.AddRange(comments);
                    await context.SaveChangesAsync();
                }
            }
        }

        private static async Task<IdentityUser> EnsureUserAsync(
            UserManager<IdentityUser> userManager,
            string email,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Nu s-a putut crea utilizatorul seed '{email}': {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }
    }
}

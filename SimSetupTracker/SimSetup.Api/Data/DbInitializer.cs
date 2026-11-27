using Microsoft.EntityFrameworkCore;
using SimSetup.Shared.Models;

namespace SimSetup.Api.Data;

/// <summary>
/// Ensures the SQLite database schema is healthy and seeds realistic presentation data idempotently.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context, ILogger logger)
    {
        await EnsureDatabaseHealthyAndMigratedAsync(context, logger);
        await SeedCarsAsync(context);
        await SeedTracksAsync(context);
        await SeedSetupsAsync(context);
    }

    private static async Task EnsureDatabaseHealthyAndMigratedAsync(AppDbContext context, ILogger logger)
    {
        await context.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = context.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode = DELETE; PRAGMA synchronous = FULL;";
            await cmd.ExecuteNonQueryAsync();

            // Clear any orphaned EF migration lock left by an abruptly terminated process.
            cmd.CommandText = "SELECT COUNT(*) FROM \"sqlite_master\" WHERE \"name\" = '__EFMigrationsLock' AND \"type\" = 'table';";
            var lockTableExists = Convert.ToInt64(await cmd.ExecuteScalarAsync()) > 0;
            if (lockTableExists)
            {
                cmd.CommandText = "DELETE FROM \"__EFMigrationsLock\" WHERE \"Id\" = 1;";
                await cmd.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }

        await context.Database.MigrateAsync();
        logger.LogInformation("Database migrations verified successfully.");
    }

    private static async Task SeedCarsAsync(AppDbContext context)
    {
        var presentationCars = new (string Brand, string Model, int Year)[]
        {
            ("Ferrari", "488 GT3 Evo", 2020),
            ("Porsche", "911 GT3 R (992)", 2023),
            ("BMW", "M4 GT3", 2022),
            ("McLaren", "720S GT3 Evo", 2023),
            ("Lamborghini", "Huracán GT3 Evo2", 2023),
            ("Mercedes-AMG", "GT3 Evo", 2020),
            ("Aston Martin", "Vantage AMR GT3", 2024),
            ("Audi", "R8 LMS GT3 Evo II", 2022),
            ("Porsche", "911 GT3 Cup (992)", 2022),
            ("Dallara", "P217 LMP2", 2020)
        };

        var existingCars = await context.Cars
            .AsNoTracking()
            .Select(c => new { c.Brand, c.Model, c.Year })
            .ToListAsync();

        var existingKeys = existingCars
            .Select(c => $"{c.Brand}|{c.Model}|{c.Year}".ToLowerInvariant())
            .ToHashSet();

        var newCars = presentationCars
            .Where(c => !existingKeys.Contains($"{c.Brand}|{c.Model}|{c.Year}".ToLowerInvariant()))
            .Select(c => new Car(c.Brand, c.Model, c.Year))
            .ToList();

        if (newCars.Count > 0)
        {
            context.Cars.AddRange(newCars);
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedTracksAsync(AppDbContext context)
    {
        var presentationTracks = new (string Name, string Country, double LengthKm)[]
        {
            ("Circuit de Spa-Francorchamps", "Belgium", 7.004),
            ("Autodromo Nazionale Monza", "Italy", 5.793),
            ("Nürburgring GP", "Germany", 5.148),
            ("Silverstone Circuit", "United Kingdom", 5.891),
            ("Autodromo Enzo e Dino Ferrari (Imola)", "Italy", 4.909),
            ("Mount Panorama Circuit", "Australia", 6.213),
            ("Suzuka International Racing Course", "Japan", 5.807),
            ("Circuit de la Sarthe (Le Mans)", "France", 13.626),
            ("WeatherTech Raceway Laguna Seca", "United States", 3.602),
            ("Circuit Zandvoort", "Netherlands", 4.259)
        };

        var existingNames = (await context.Tracks
            .AsNoTracking()
            .Select(t => t.Name)
            .ToListAsync())
            .Select(n => n.ToLowerInvariant())
            .ToHashSet();

        var newTracks = presentationTracks
            .Where(t => !existingNames.Contains(t.Name.ToLowerInvariant()))
            .Select(t => new Track(t.Name, t.Country, t.LengthKm))
            .ToList();

        if (newTracks.Count > 0)
        {
            context.Tracks.AddRange(newTracks);
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedSetupsAsync(AppDbContext context)
    {
        var cars = await context.Cars.AsNoTracking().ToListAsync();
        var tracks = await context.Tracks.AsNoTracking().ToListAsync();

        int? CarId(string brand, string model) =>
            cars.FirstOrDefault(c => c.Brand == brand && c.Model == model)?.Id;

        int? TrackId(string name) =>
            tracks.FirstOrDefault(t => t.Name == name)?.Id;

        var existingSignatures = (await context.Setups
            .AsNoTracking()
            .Select(s => new { s.CarId, s.TrackId, s.LapTime })
            .ToListAsync())
            .Select(s => $"{s.CarId}|{s.TrackId}|{s.LapTime.Ticks}")
            .ToHashSet();

        var baseDate = new DateTime(2026, 10, 15, 10, 0, 0, DateTimeKind.Utc);
        var setupsToAdd = new List<Setup>();

        void TryAdd(
            string brand,
            string model,
            string trackName,
            string lapTime,
            double pFront,
            double pRear,
            int aeroFront,
            int aeroRear,
            string notes,
            int hoursOffset)
        {
            var cId = CarId(brand, model);
            var tId = TrackId(trackName);
            if (cId is null || tId is null) return;

            var parsedLap = TimeSpan.Parse(lapTime);
            var sig = $"{cId.Value}|{tId.Value}|{parsedLap.Ticks}";
            if (existingSignatures.Contains(sig)) return;

            existingSignatures.Add(sig);
            var setup = new Setup(cId.Value, tId.Value, parsedLap, pFront, pRear, aeroFront, aeroRear, notes)
            {
                CreatedAt = baseDate.AddHours(hoursOffset)
            };
            setupsToAdd.Add(setup);
        }

        // Ferrari 488 GT3 Evo @ Spa-Francorchamps (setup 00:02:18.450 already seeded by InitialCreate)
        TryAdd("Ferrari", "488 GT3 Evo", "Circuit de Spa-Francorchamps", "00:02:17.320", 26.8, 26.6, 5, 6,
            "Kwalifikacyjny niski docisk, optymalne ciśnienie na gorący asfalt (23°C).", 4);
        TryAdd("Ferrari", "488 GT3 Evo", "Circuit de Spa-Francorchamps", "00:02:17.890", 27.1, 26.9, 4, 7,
            "Wyścigowy balans na pełny zbiornik, mniejsza degradacja w Stavelot.", 2);

        // Porsche 911 GT3 R (992) @ Spa-Francorchamps
        TryAdd("Porsche", "911 GT3 R (992)", "Circuit de Spa-Francorchamps", "00:02:16.940", 26.7, 26.5, 6, 8,
            "Agresywny przód w Pouhon, świetna trakcja na wyjściu z La Source.", 12);
        TryAdd("Porsche", "911 GT3 R (992)", "Circuit de Spa-Francorchamps", "00:02:17.510", 27.0, 26.8, 5, 9,
            "Stabilny tył przez Raidillon, bezpieczny wariant na stint 45 min.", 10);
        TryAdd("Porsche", "911 GT3 R (992)", "Circuit de Spa-Francorchamps", "00:02:18.180", 27.4, 27.3, 6, 10,
            "Setup bazowy przed korektą ciśnień na ciepło.", 8);

        // Porsche 911 GT3 R (992) @ Nürburgring GP
        TryAdd("Porsche", "911 GT3 R (992)", "Nürburgring GP", "00:01:54.215", 26.8, 26.7, 8, 11,
            "Wysoki docisk w sekcji Schumacher-S, miększy tylny stabilizator.", 20);
        TryAdd("Porsche", "911 GT3 R (992)", "Nürburgring GP", "00:01:54.780", 27.2, 27.0, 7, 10,
            "Dobra stabilność na hamowaniu do T1 i szykany NGK.", 18);
        TryAdd("Porsche", "911 GT3 R (992)", "Nürburgring GP", "00:01:55.340", 27.6, 27.5, 6, 9,
            "Pierwszy przejazd referencyjny na twardszych sprężynach.", 16);

        // BMW M4 GT3 @ Autodromo Nazionale Monza
        TryAdd("BMW", "M4 GT3", "Autodromo Nazionale Monza", "00:01:46.840", 26.6, 26.4, 1, 2,
            "Ultra-niski opór aerodynamiczny, +6 km/h na końcu prostej startowej.", 30);
        TryAdd("BMW", "M4 GT3", "Autodromo Nazionale Monza", "00:01:47.310", 26.9, 26.8, 2, 4,
            "Lepsze hamowanie do Prima Variante i stabilność w Ascari.", 28);
        TryAdd("BMW", "M4 GT3", "Autodromo Nazionale Monza", "00:01:48.050", 27.3, 27.2, 3, 5,
            "Konserwatywny wariant na wysoki krawężnik w Variante della Roggia.", 26);

        // McLaren 720S GT3 Evo @ Silverstone Circuit
        TryAdd("McLaren", "720S GT3 Evo", "Silverstone Circuit", "00:01:57.610", 26.7, 26.6, 7, 9,
            "Zbalansowany docisk w Maggotts-Becketts, neutralny balans w Stowe.", 40);
        TryAdd("McLaren", "720S GT3 Evo", "Silverstone Circuit", "00:01:58.190", 27.1, 27.0, 6, 8,
            "Mniejsze zużycie lewej przedniej opony w Copse.", 38);

        // Lamborghini Huracán GT3 Evo2 @ Imola
        TryAdd("Lamborghini", "Huracán GT3 Evo2", "Autodromo Enzo e Dino Ferrari (Imola)", "00:01:41.120", 26.8, 26.5, 7, 10,
            "Skuteczne pochłanianie krawężników w Variante Alta i Piratella.", 50);
        TryAdd("Lamborghini", "Huracán GT3 Evo2", "Autodromo Enzo e Dino Ferrari (Imola)", "00:01:41.790", 27.2, 27.1, 8, 11,
            "Bezpieczny setup wyścigowy, stabilne wyjście z Rivazza.", 48);

        // Mercedes-AMG GT3 Evo @ Mount Panorama Circuit
        TryAdd("Mercedes-AMG", "GT3 Evo", "Mount Panorama Circuit", "00:02:01.480", 26.9, 26.7, 5, 7,
            "Pewny przód na szczycie góry, kompromis prędkości na Conrod Straight.", 60);
        TryAdd("Mercedes-AMG", "GT3 Evo", "Mount Panorama Circuit", "00:02:02.150", 27.3, 27.2, 6, 8,
            "Większy docisk w sekcji Skyline i The Dipper.", 58);

        // Audi R8 LMS GT3 Evo II @ Circuit Zandvoort
        TryAdd("Audi", "R8 LMS GT3 Evo II", "Circuit Zandvoort", "00:01:36.290", 26.7, 26.5, 9, 12,
            "Maksymalny docisk w pochylonym Hugenholzbocht i Scheivlak.", 70);
        TryAdd("Audi", "R8 LMS GT3 Evo II", "Circuit Zandvoort", "00:01:36.880", 27.0, 26.9, 8, 10,
            "Mniej nerwowy tył przy zmianach kierunku w S-bocht.", 68);

        // Aston Martin Vantage AMR GT3 @ Suzuka
        TryAdd("Aston Martin", "Vantage AMR GT3", "Suzuka International Racing Course", "00:02:00.540", 26.8, 26.6, 7, 9,
            "Płynny rytm w pierwszym sektorze Esses, dobra prędkość na 130R.", 80);
        TryAdd("Aston Martin", "Vantage AMR GT3", "Suzuka International Racing Course", "00:02:01.190", 27.1, 27.0, 6, 8,
            "Wariant na dłuższy przejazd z mniejszym zużyciem opon.", 78);

        // Dallara P217 LMP2 @ Le Mans
        TryAdd("Dallara", "P217 LMP2", "Circuit de la Sarthe (Le Mans)", "00:03:26.840", 25.4, 25.2, 2, 3,
            "Pakiet Le Mans low-drag, bardzo wysoka prędkość maksymalna na Mulsanne.", 90);
        TryAdd("Dallara", "P217 LMP2", "Circuit de la Sarthe (Le Mans)", "00:03:27.910", 25.8, 25.6, 3, 5,
            "Większa przyczepność w zakrętach Porsche i stabilność na nocny stint.", 88);

        if (setupsToAdd.Count > 0)
        {
            context.Setups.AddRange(setupsToAdd);
            await context.SaveChangesAsync();
        }
    }
}

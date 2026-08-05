using Microsoft.EntityFrameworkCore;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Entities.Configurations;
using SP2026.Infrastructure.Enums;

namespace SP2026.Infrastructure;

public class MyDbContext : DbContext
{
    public MyDbContext(DbContextOptions<MyDbContext> options) : base(options) { }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<StatusHistory> StatusHistories { get; set; }
    public DbSet<Image> Images { get; set; }
    public DbSet<Report> Reports { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        new UserEntityTypeConfiguration().Configure(modelBuilder.Entity<User>());
        new StatusHistoryEntityTypeConfiguration().Configure(modelBuilder.Entity<StatusHistory>());
        new CommentEntityTypeConfiguration().Configure(modelBuilder.Entity<Comment>());
        new ImageEntityTypeConfiguration().Configure(modelBuilder.Entity<Image>());
        new ReportEntityTypeConfiguration().Configure(modelBuilder.Entity<Report>());
    }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);

        optionsBuilder
            .UseSeeding((context, _) => SeedData((MyDbContext)context))
            .UseAsyncSeeding(async (context, _, ct) => await SeedDataAsync((MyDbContext)context));
    }
    private void SeedData(MyDbContext context)
    {
        var romanianTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Europe Standard Time");
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, romanianTimeZone);


        context.Images.ExecuteDelete();
        context.Reports.ExecuteDelete();


        var user1 = context.Users.FirstOrDefault(u => u.Email == "user1@example.com")
                    ?? new User { Name = "arta123", Email = "user1@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoPassword1!"), IsAdmin = false };
        if (context.Entry(user1).State == EntityState.Detached) context.Users.Add(user1);

        var user2 = context.Users.FirstOrDefault(u => u.Email == "user2@example.com")
                    ?? new User { Name = "restanta9", Email = "user2@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoPassword1!"), IsAdmin = false };
        if (context.Entry(user2).State == EntityState.Detached) context.Users.Add(user2);

        var user3 = context.Users.FirstOrDefault(u => u.Email == "user3@example.com")
                    ?? new User { Name = "ifyouknowyouknow", Email = "user3@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoPassword1!"), IsAdmin = false };
        if (context.Entry(user3).State == EntityState.Detached) context.Users.Add(user3);

        var admin = context.Users.FirstOrDefault(u => u.Email == "admin@example.com")
            ?? new User { Name = "Admin", Email = "admin@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoAdmin1!"), IsAdmin = true };
        if (context.Entry(admin).State == EntityState.Detached) context.Users.Add(admin);

        context.SaveChanges();

        if (!context.Reports.Any())
        {
            // Report 1
            var report1 = new Report
            {
                Title = "Gropi pe Strada Sărăriei",
                Location = "Strada Sărăriei, Iași (între str. 1 Decembrie și str. Vasile Alecsandri)",
                Description = "Drumul are gropi adânci care afectează circulația. Necesită reparare urgentă.",
                Status = StatusEnum.Resolved,
                Category = CategoryEnum.Roads,
                CreatedAt = now.AddDays(-3),
                User = user2
            };

            report1.Comments.Add(new Comment { Content = "Am lovit roata la mașină aici ieri! Trebuie reparat urgent.", CreatedAt = now.AddDays(-2.5) });
            report1.Comments.Add(new Comment { Content = "Primăria a fost anunțată de mai multe ori, dar nu a acționat.", CreatedAt = now.AddDays(-2) });
            report1.Images.Add(new Image
            {
                Id = new Guid("6e58cd6b-0a29-471e-b3f1-7330d838a734"),
                BlobName = "6e58cd6b-0a29-471e-b3f1-7330d838a734.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/6e58cd6b-0a29-471e-b3f1-7330d838a734.jpg"
            });
            report1.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-3) });
            report1.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-2) });
            report1.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Resolved, ChangedAt = now.AddDays(-1) });

            context.Reports.Add(report1);

            // Report 2
            var report2 = new Report
            {
                Title = "Semafor defect pe Bulevardul Independentei",
                Location = "Bulevardul Independentei, intersecție cu str. Cuza Vodă, Iași",
                Description = "Semaforul nu funcționează de 2 zile. Traficul este haotic.",
                Status = StatusEnum.Resolved,
                Category = CategoryEnum.Signage,
                CreatedAt = now.AddDays(-6),
                User = user3
            };
            report2.Comments.Add(new Comment { Content = "Am stat 30 de minute în trafic din cauza asta!", CreatedAt = now.AddDays(-5) });
            report2.Comments.Add(new Comment { Content = "Politiștii dirijează manual, dar e nevoie de o soluție permanentă.", CreatedAt = now.AddDays(-4.5) });
            report2.Images.Add(new Image { 
                Id = new Guid("8ae94987-f0e9-474d-a0c0-5c49f21de97f"),
                BlobName = "8ae94987-f0e9-474d-a0c0-5c49f21de97f.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/8ae94987-f0e9-474d-a0c0-5c49f21de97f.jpg"
            });
            report2.Images.Add(new Image { 
                Id = new Guid("ac9e5481-4f94-427f-92db-f05eae756bd1"),
                BlobName = "ac9e5481-4f94-427f-92db-f05eae756bd1.jpg", 
                Path = "https://yourstorageaccount.blob.core.windows.net/images/ac9e5481-4f94-427f-92db-f05eae756bd1.jpg"
            });
            report2.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-6)});
            report2.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-5) });
            report2.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Resolved, ChangedAt = now.AddDays(-4) });

            context.Reports.Add(report2);

            // Report 3
            var report3 = new Report
            {
                Title = "Iluminat stradal defect în Piața Unirii",
                Location = "Piața Unirii, lângă Palatul Culturii, Iași",
                Description = "Lămpile stradale nu funcționează de o săptămână. Zona este periculoasă noaptea.",
                Status = StatusEnum.Resolved,
                Category = CategoryEnum.Lighting,
                CreatedAt = now.AddDays(-9),
                User = user1
            };
            report3.Comments.Add(new Comment { Content = "Am văzut oameni căzând aici noaptea trecută.", CreatedAt = now.AddDays(-8) });
            report3.Comments.Add(new Comment { Content = "Ar trebui verificat și cablajul electric.", CreatedAt = now.AddDays(-7.5) });
            report3.Images.Add(new Image { 
                Id = new Guid("e8574754-8238-41d6-ab26-ae1eb30cf071"),
                BlobName = "e8574754-8238-41d6-ab26-ae1eb30cf071.jpg", 
                Path = "https://yourstorageaccount.blob.core.windows.net/images/e8574754-8238-41d6-ab26-ae1eb30cf071.jpg"
            });
            report3.Images.Add(new Image { 
                Id = new Guid("4cfa60c9-151f-45d1-860c-a014960d359a"),
                BlobName = "4cfa60c9-151f-45d1-860c-a014960d359a.jpg", 
                Path = "https://yourstorageaccount.blob.core.windows.net/images/4cfa60c9-151f-45d1-860c-a014960d359a.jpg"
            });
            report3.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-9) });
            report3.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-8) });
            report3.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Resolved, ChangedAt = now.AddDays(-7) });

            context.Reports.Add(report3);

            // Report 4
            var report4 = new Report
            {
                Title = "Trotuar avariat pe Strada Vasile Alecsandri",
                Location = "Strada Vasile Alecsandri, între str. Sărăriei și str. Lăpușneanu, Iași",
                Description = "Trotuarul este crăpat și ridicat. Pericol pentru pietoni.",
                Status = StatusEnum.Submitted,
                Category = CategoryEnum.Roads,
                CreatedAt = now.AddDays(-1),
                User = user2
            };
            report4.Comments.Add(new Comment { Content = "Am căzut aici cu bicicleta. Trebuie reparat!", CreatedAt = now.AddHours(-12) });
            report4.Comments.Add(new Comment { Content = "Problema există de luni de zile.", CreatedAt = now.AddHours(-6) });
            report4.Images.Add(new Image {
                Id = new Guid("95409c57-5839-4092-9ad1-1d9077c612cf"),
                BlobName = "95409c57-5839-4092-9ad1-1d9077c612cf.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/95409c57-5839-4092-9ad1-1d9077c612cf.jpg"
            });
            report4.Images.Add(new Image {
                Id = new Guid("fddd635f-2d3e-45cf-b42a-574b31d4047f"),
                BlobName = "fddd635f-2d3e-45cf-b42a-574b31d4047f",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/fddd635f-2d3e-45cf-b42a-574b31d4047f.jpg"
            });

            context.Reports.Add(report4);

            // Report 5
            var report5 = new Report
            {
                Title = "Gunoi necollectat pe Strada Mihai Eminescu",
                Location = "Strada Mihai Eminescu, lângă Parcul Copou, Iași",
                Description = "Containerul de gunoi este plin de o săptămână. Miros neplăcut.",
                Status = StatusEnum.Submitted,
                Category = CategoryEnum.Sanitation,
                CreatedAt = now,
                User = user3
            };
            report5.Comments.Add(new Comment { Content = "Nu mai pot deschide geamul din cauza mirosului.", CreatedAt = now.AddHours(-3) });
            report5.Comments.Add(new Comment { Content = "Salubritatea nu a venit de mult timp aici.", CreatedAt = now.AddHours(-1) });
            report5.Images.Add(new Image { 
                Id = new Guid("a9bf4b2c-ec26-4dff-b4e6-c758d4dde16c"),
                BlobName = "a9bf4b2c-ec26-4dff-b4e6-c758d4dde16c.jpg", 
                Path = "https://yourstorageaccount.blob.core.windows.net/images/a9bf4b2c-ec26-4dff-b4e6-c758d4dde16c.jpg"
            });
            report5.Images.Add(new Image { 
                Id = new Guid("8ec0646a-5e90-4cc3-b963-aa8db696da80"),
                BlobName = "8ec0646a-5e90-4cc3-b963-aa8db696da80.jpg", 
                Path = "https://yourstorageaccount.blob.core.windows.net/images/8ec0646a-5e90-4cc3-b963-aa8db696da80.jpg"
            });

            context.Reports.Add(report5);
            // Report 6
            var report6 = new Report
            {
                Title = "Canal de scurgere blocat pe Strada Alexandru cel Bun",
                Location = "Strada Alexandru cel Bun, lângă intersecția cu Bulevardul Carol I, Iași",
                Description = "Canalul de scurgere este blocat și provoacă inundații pe trotuar la fiecare ploaie. Apa stagnează și creează pericol pentru pietoni.",
                Status = StatusEnum.InProgress,
                Category = CategoryEnum.Water,
                CreatedAt = now.AddDays(-5),
                User = user1
            };
            report6.Comments.Add(new Comment { Content = "La ultima ploaie apa a ajuns până la intrarea în bloc.", CreatedAt = now.AddDays(-4) });
            report6.Comments.Add(new Comment { Content = "Am sunat la primărie și mi s-a spus că se lucrează la asta.", CreatedAt = now.AddDays(-3) });
            report6.Images.Add(new Image
            {
                Id = new Guid("757f79e5-18d9-4851-a19d-5b0450103e0a"),
                BlobName = "757f79e5-18d9-4851-a19d-5b0450103e0a.png",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/757f79e5-18d9-4851-a19d-5b0450103e0a.png"
            });
            report6.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-5) });
            report6.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-3) });
            context.Reports.Add(report6);

            // Report 7
            var report7 = new Report
            {
                Title = "Parc degradat în Cartierul Tătărași",
                Location = "Parcul Tătărași, Strada Vasile Lupu, Iași",
                Description = "Băncile din parc sunt rupte, coșurile de gunoi lipsesc și aleile sunt pline de gropi. Parcul este folosit zilnic de familii cu copii.",
                Status = StatusEnum.InProgress,
                Category = CategoryEnum.Parks,
                CreatedAt = now.AddDays(-7),
                User = user2
            };
            report7.Comments.Add(new Comment { Content = "Copiii mei nu mai pot juca în siguranță aici.", CreatedAt = now.AddDays(-6) });
            report7.Comments.Add(new Comment { Content = "Au venit muncitorii să evalueze situația ieri.", CreatedAt = now.AddDays(-2) });
            report7.Images.Add(new Image
            {
                Id = new Guid("5ede52fa-9407-4b13-b9e3-9b1f977f9340"),
                BlobName = "5ede52fa-9407-4b13-b9e3-9b1f977f9340.png",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/5ede52fa-9407-4b13-b9e3-9b1f977f9340.png"
            });
            report7.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-7) });
            report7.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-4) });
            context.Reports.Add(report7);

            // Report 8
            var report8 = new Report
            {
                Title = "Indicator rutier lipsă pe Șoseaua Națională",
                Location = "Șoseaua Națională, intersecție cu Strada Bucium, Iași",
                Description = "Indicatorul de prioritate a fost doborât probabil într-un accident și nu a fost înlocuit. Intersecția este periculoasă fără semnalizare.",
                Status = StatusEnum.InProgress,
                Category = CategoryEnum.Signage,
                CreatedAt = now.AddDays(-4),
                User = user3
            };
            report8.Comments.Add(new Comment { Content = "Au fost aproape două accidente aici săptămâna trecută.", CreatedAt = now.AddDays(-3) });
            report8.Comments.Add(new Comment { Content = "Poliția rutieră a fost sesizată și confirmă problema.", CreatedAt = now.AddDays(-1) });
            report8.Images.Add(new Image
            {
                Id = new Guid("6cd1f5d0-23a4-4611-b6f2-e4c17c554ec6"),
                BlobName = "6cd1f5d0-23a4-4611-b6f2-e4c17c554ec6.png",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/6cd1f5d0-23a4-4611-b6f2-e4c17c554ec6.png"
            });
            report8.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-4) });
            report8.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-2) });
            context.Reports.Add(report8);

            context.SaveChanges();
        }
    }
    private async Task SeedDataAsync(MyDbContext context)
    {
        var romanianTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Europe Standard Time");
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, romanianTimeZone);

        await context.Images.ExecuteDeleteAsync();
        await context.Reports.ExecuteDeleteAsync();


        var user1 = await context.Users.FirstOrDefaultAsync(u => u.Email == "user1@example.com")
                    ?? new User { Name = "arta123", Email = "user1@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoPassword1!"), IsAdmin = false };
        if (context.Entry(user1).State == EntityState.Detached) context.Users.Add(user1);

        var user2 = await context.Users.FirstOrDefaultAsync(u => u.Email == "user2@example.com")
                    ?? new User { Name = "restanta9", Email = "user2@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoPassword1!"), IsAdmin = false };
        if (context.Entry(user2).State == EntityState.Detached) context.Users.Add(user2);

        var user3 = await context.Users.FirstOrDefaultAsync(u => u.Email == "user3@example.com")
                    ?? new User { Name = "ifyouknowyouknow", Email = "user3@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoPassword1!"), IsAdmin = false };
        if (context.Entry(user3).State == EntityState.Detached) context.Users.Add(user3);

        var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com")
            ?? new User { Name = "Admin", Email = "admin@example.com", HashPassword = BCrypt.Net.BCrypt.HashPassword("ChangeMeDemoAdmin1!"), IsAdmin = true };
        if (context.Entry(admin).State == EntityState.Detached) context.Users.Add(admin);

        await context.SaveChangesAsync();

        if (!await context.Reports.AnyAsync())
        {
            // Report 1
            var report1 = new Report
            {
                Title = "Gropi pe Strada Sărăriei",
                Location = "Strada Sărăriei, Iași (între str. 1 Decembrie și str. Vasile Alecsandri)",
                Description = "Drumul are gropi adânci care afectează circulația. Necesită reparare urgentă.",
                Status = StatusEnum.Resolved,
                Category = CategoryEnum.Roads,
                CreatedAt = now.AddDays(-3),
                User = user2 
            };
            report1.Comments.Add(new Comment { Content = "Am lovit roata la mașină aici ieri! Trebuie reparat urgent.", CreatedAt = now.AddDays(-2.5) });
            report1.Comments.Add(new Comment { Content = "Primăria a fost anunțată de mai multe ori, dar nu a acționat.", CreatedAt = now.AddDays(-2) });
            report1.Images.Add(new Image {
                Id = new Guid("6e58cd6b-0a29-471e-b3f1-7330d838a734"),
                BlobName = "6e58cd6b-0a29-471e-b3f1-7330d838a734.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/6e58cd6b-0a29-471e-b3f1-7330d838a734.jpg"
            });
            report1.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-3) });
            report1.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-2) });
            report1.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Resolved, ChangedAt = now.AddDays(-1) });

            context.Reports.Add(report1);

            // Report 2
            var report2 = new Report
            {
                Title = "Semafor defect pe Bulevardul Independentei",
                Location = "Bulevardul Independentei, intersecție cu str. Cuza Vodă, Iași",
                Description = "Semaforul nu funcționează de 2 zile. Traficul este haotic.",
                Status = StatusEnum.Resolved,
                Category = CategoryEnum.Signage,
                CreatedAt = now.AddDays(-6),
                User = user3
            };
            report2.Comments.Add(new Comment { Content = "Am stat 30 de minute în trafic din cauza asta!", CreatedAt = now.AddDays(-5) });
            report2.Comments.Add(new Comment { Content = "Politiștii dirijează manual, dar e nevoie de o soluție permanentă.", CreatedAt = now.AddDays(-4.5) });
            report2.Images.Add(new Image
            {
                Id = new Guid("8ae94987-f0e9-474d-a0c0-5c49f21de97f"),
                BlobName = "8ae94987-f0e9-474d-a0c0-5c49f21de97f.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/8ae94987-f0e9-474d-a0c0-5c49f21de97f.jpg"
            });
            report2.Images.Add(new Image
            {
                Id = new Guid("ac9e5481-4f94-427f-92db-f05eae756bd1"),
                BlobName = "ac9e5481-4f94-427f-92db-f05eae756bd1.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/ac9e5481-4f94-427f-92db-f05eae756bd1.jpg"
            });
            report2.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-6) });
            report2.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-5) });
            report2.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Resolved, ChangedAt = now.AddDays(-4) });

            context.Reports.Add(report2);

            // Report 3
            var report3 = new Report
            {
                Title = "Iluminat stradal defect în Piața Unirii",
                Location = "Piața Unirii, lângă Palatul Culturii, Iași",
                Description = "Lămpile stradale nu funcționează de o săptămână. Zona este periculoasă noaptea.",
                Status = StatusEnum.Resolved,
                Category = CategoryEnum.Lighting,
                CreatedAt = now.AddDays(-9),
                User = user1
            };
            report3.Comments.Add(new Comment { Content = "Am văzut oameni căzând aici noaptea trecută.", CreatedAt = now.AddDays(-8) });
            report3.Comments.Add(new Comment { Content = "Ar trebui verificat și cablajul electric.", CreatedAt = now.AddDays(-7.5) });
            report3.Images.Add(new Image
            {
                Id = new Guid("e8574754-8238-41d6-ab26-ae1eb30cf071"),
                BlobName = "e8574754-8238-41d6-ab26-ae1eb30cf071.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/e8574754-8238-41d6-ab26-ae1eb30cf071.jpg"
            });
            report3.Images.Add(new Image
            {
                Id = new Guid("4cfa60c9-151f-45d1-860c-a014960d359a"),
                BlobName = "4cfa60c9-151f-45d1-860c-a014960d359a.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/4cfa60c9-151f-45d1-860c-a014960d359a.jpg"
            });
            report3.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-9) });
            report3.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-8) });
            report3.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Resolved, ChangedAt = now.AddDays(-7) });

            context.Reports.Add(report3);

            // Report 4
            var report4 = new Report
            {
                Title = "Trotuar avariat pe Strada Vasile Alecsandri",
                Location = "Strada Vasile Alecsandri, între str. Sărăriei și str. Lăpușneanu, Iași",
                Description = "Trotuarul este crăpat și ridicat. Pericol pentru pietoni.",
                Status = StatusEnum.Submitted,
                Category = CategoryEnum.Roads,
                CreatedAt = now.AddDays(-1),
                User = user2
            };
            report4.Comments.Add(new Comment { Content = "Am căzut aici cu bicicleta. Trebuie reparat!", CreatedAt = now.AddHours(-12) });
            report4.Comments.Add(new Comment { Content = "Problema există de luni de zile.", CreatedAt = now.AddHours(-6) });
            report4.Images.Add(new Image
            {
                Id = new Guid("95409c57-5839-4092-9ad1-1d9077c612cf"),
                BlobName = "95409c57-5839-4092-9ad1-1d9077c612cf.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/95409c57-5839-4092-9ad1-1d9077c612cf.jpg"
            });
            report4.Images.Add(new Image
            {
                Id = new Guid("fddd635f-2d3e-45cf-b42a-574b31d4047f"),
                BlobName = "fddd635f-2d3e-45cf-b42a-574b31d4047f",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/fddd635f-2d3e-45cf-b42a-574b31d4047f.jpg"
            });

            context.Reports.Add(report4);

            // Report 5
            var report5 = new Report
            {
                Title = "Gunoi necollectat pe Strada Mihai Eminescu",
                Location = "Strada Mihai Eminescu, lângă Parcul Copou, Iași",
                Description = "Containerul de gunoi este plin de o săptămână. Miros neplăcut.",
                Status = StatusEnum.Submitted,
                Category = CategoryEnum.Sanitation,
                CreatedAt = now,
                User = user3
            };
            report5.Comments.Add(new Comment { Content = "Nu mai pot deschide geamul din cauza mirosului.", CreatedAt = now.AddHours(-3) });
            report5.Comments.Add(new Comment { Content = "Salubritatea nu a venit de mult timp aici.", CreatedAt = now.AddHours(-1) });
            report5.Images.Add(new Image
            {
                Id = new Guid("a9bf4b2c-ec26-4dff-b4e6-c758d4dde16c"),
                BlobName = "a9bf4b2c-ec26-4dff-b4e6-c758d4dde16c.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/a9bf4b2c-ec26-4dff-b4e6-c758d4dde16c.jpg"
            });
            report5.Images.Add(new Image
            {
                Id = new Guid("8ec0646a-5e90-4cc3-b963-aa8db696da80"),
                BlobName = "8ec0646a-5e90-4cc3-b963-aa8db696da80.jpg",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/8ec0646a-5e90-4cc3-b963-aa8db696da80.jpg"
            });

            context.Reports.Add(report5);

            // Report 6
            var report6 = new Report
            {
                Title = "Canal de scurgere blocat pe Strada Alexandru cel Bun",
                Location = "Strada Alexandru cel Bun, lângă intersecția cu Bulevardul Carol I, Iași",
                Description = "Canalul de scurgere este blocat și provoacă inundații pe trotuar la fiecare ploaie. Apa stagnează și creează pericol pentru pietoni.",
                Status = StatusEnum.InProgress,
                Category = CategoryEnum.Water,
                CreatedAt = now.AddDays(-5),
                User = user1
            };
            report6.Comments.Add(new Comment { Content = "La ultima ploaie apa a ajuns până la intrarea în bloc.", CreatedAt = now.AddDays(-4) });
            report6.Comments.Add(new Comment { Content = "Am sunat la primărie și mi s-a spus că se lucrează la asta.", CreatedAt = now.AddDays(-3) });
            report6.Images.Add(new Image
            {
                Id = new Guid("757f79e5-18d9-4851-a19d-5b0450103e0a"),
                BlobName = "757f79e5-18d9-4851-a19d-5b0450103e0a.png",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/757f79e5-18d9-4851-a19d-5b0450103e0a.png"
            });
            report6.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-5) });
            report6.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-3) });
            context.Reports.Add(report6);

            // Report 7
            var report7 = new Report
            {
                Title = "Parc degradat în Cartierul Tătărași",
                Location = "Parcul Tătărași, Strada Vasile Lupu, Iași",
                Description = "Băncile din parc sunt rupte, coșurile de gunoi lipsesc și aleile sunt pline de gropi. Parcul este folosit zilnic de familii cu copii.",
                Status = StatusEnum.InProgress,
                Category = CategoryEnum.Parks,
                CreatedAt = now.AddDays(-7),
                User = user2
            };
            report7.Comments.Add(new Comment { Content = "Copiii mei nu mai pot juca în siguranță aici.", CreatedAt = now.AddDays(-6) });
            report7.Comments.Add(new Comment { Content = "Au venit muncitorii să evalueze situația ieri.", CreatedAt = now.AddDays(-2) });
            report7.Images.Add(new Image
            {
                Id = new Guid("5ede52fa-9407-4b13-b9e3-9b1f977f9340"),
                BlobName = "5ede52fa-9407-4b13-b9e3-9b1f977f9340.png",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/5ede52fa-9407-4b13-b9e3-9b1f977f9340.png"
            });
            report7.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-7) });
            report7.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-4) });
            context.Reports.Add(report7);

            // Report 8
            var report8 = new Report
            {
                Title = "Indicator rutier lipsă pe Șoseaua Națională",
                Location = "Șoseaua Națională, intersecție cu Strada Bucium, Iași",
                Description = "Indicatorul de prioritate a fost doborât probabil într-un accident și nu a fost înlocuit. Intersecția este periculoasă fără semnalizare.",
                Status = StatusEnum.InProgress,
                Category = CategoryEnum.Signage,
                CreatedAt = now.AddDays(-4),
                User = user3
            };
            report8.Comments.Add(new Comment { Content = "Au fost aproape două accidente aici săptămâna trecută.", CreatedAt = now.AddDays(-3) });
            report8.Comments.Add(new Comment { Content = "Poliția rutieră a fost sesizată și confirmă problema.", CreatedAt = now.AddDays(-1) });
            report8.Images.Add(new Image
            {
                Id = new Guid("6cd1f5d0-23a4-4611-b6f2-e4c17c554ec6"),
                BlobName = "6cd1f5d0-23a4-4611-b6f2-e4c17c554ec6.png",
                Path = "https://yourstorageaccount.blob.core.windows.net/images/6cd1f5d0-23a4-4611-b6f2-e4c17c554ec6.png"
            });
            report8.StatusHistories.Add(new StatusHistory { Status = StatusEnum.Submitted, ChangedAt = now.AddDays(-4) });
            report8.StatusHistories.Add(new StatusHistory { Status = StatusEnum.InProgress, ChangedAt = now.AddDays(-2) });
            context.Reports.Add(report8);

            await context.SaveChangesAsync();

        }
    }
}
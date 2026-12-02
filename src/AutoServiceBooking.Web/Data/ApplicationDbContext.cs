using AutoServiceBooking.Web.Models;
using AutoServiceBooking.Web.Models.Users;
using Microsoft.EntityFrameworkCore;

namespace AutoServiceBooking.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> Users { get; set; }

        public DbSet<ClientUser> Clients { get; set; }

        public DbSet<AdminUser> Admins { get; set; }

        public DbSet<AutoService> AutoServices { get; set; }

        public DbSet<Vehicle> Vehicles { get; set; }

        public DbSet<Booking> Bookings { get; set; }
        public DbSet<BookingGuestVehicle> BookingGuestVehicles { get; set; }

        public DbSet<BlockedDate> BlockedDates { get; set; }

        public DbSet<MaterialCategory> MaterialCategories { get; set; }

        public DbSet<Material> Materials { get; set; }

        public DbSet<BookingMaterial> BookingMaterials { get; set; }

        public DbSet<MaterialStockEntry> MaterialStockEntries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.ToTable("Users");

                entity.HasKey(user => user.Id);

                entity.HasIndex(user => user.Email).IsUnique();
                entity.HasIndex(user => user.PhoneNumber).IsUnique();

                entity.Property(user => user.FullName).HasMaxLength(100).IsRequired();
                entity.Property(user => user.Email).HasMaxLength(100).IsRequired();
                entity.Property(user => user.PasswordHash).IsRequired();
                entity.Property(user => user.PhoneNumber).HasMaxLength(30);

                entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
                entity.HasDiscriminator(user => user.Role)
                    .HasValue<ClientUser>(UserRole.Client)
                    .HasValue<AdminUser>(UserRole.Admin);
            });

            modelBuilder.Entity<AutoService>(entity =>
            {
                entity.ToTable("AutoServices");

                entity.HasKey(autoService => autoService.Id);

                entity.Property(autoService => autoService.Name).HasMaxLength(100).IsRequired();
                entity.Property(autoService => autoService.Description).HasMaxLength(500).IsRequired();
                entity.Property(autoService => autoService.Price).HasColumnType("numeric(10,2)").IsRequired();
                entity.Property(autoService => autoService.DurationMinutes).IsRequired();
                entity.Property(autoService => autoService.IsActive).IsRequired();
            });

            modelBuilder.Entity<Vehicle>(entity =>
            {
                entity.ToTable("Vehicles");

                entity.HasKey(vehicle => vehicle.Id);

                entity.Property(vehicle => vehicle.Make).HasMaxLength(60).IsRequired();
                entity.Property(vehicle => vehicle.Model).HasMaxLength(60).IsRequired();
                entity.Property(vehicle => vehicle.LicensePlate).HasMaxLength(20).IsRequired();
                entity.Property(vehicle => vehicle.Year).IsRequired();
                entity.Property(vehicle => vehicle.Mileage).IsRequired();
                entity.Property(vehicle => vehicle.FuelType).HasConversion<string>().HasMaxLength(20).IsRequired();
                entity.Property(vehicle => vehicle.IsArchived).IsRequired().HasDefaultValue(false);

                entity.HasOne(vehicle => vehicle.ClientUser)
                    .WithMany(client => client.Vehicles)
                    .HasForeignKey(vehicle => vehicle.ClientUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Booking>(entity =>
            {
                entity.ToTable("Bookings");

                entity.HasKey(booking => booking.Id);

                entity.Property(booking => booking.ProblemDescription).HasMaxLength(1000);
                entity.Property(booking => booking.CustomerName).HasMaxLength(100).IsRequired();
                entity.Property(booking => booking.CustomerPhone).HasMaxLength(30).IsRequired();
                entity.Property(booking => booking.CustomerEmail).HasMaxLength(100);
                entity.Property(booking => booking.FinalPrice).HasColumnType("numeric(10,2)");
                entity.Property(booking => booking.EstimatedPrice).HasColumnType("numeric(10,2)");
                entity.Property(booking => booking.EstimatedDurationMinutes);
                entity.Property(booking => booking.AdminComment).HasMaxLength(1000);
                entity.Property(booking => booking.Status).HasConversion<string>().HasMaxLength(30).IsRequired().IsConcurrencyToken();
                entity.Property(booking => booking.ScheduledAt).IsRequired();


                entity.HasOne(booking => booking.Vehicle)
                    .WithMany(vehicle => vehicle.Bookings)
                    .HasForeignKey(booking => booking.VehicleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(booking => booking.AutoService)
                    .WithMany(autoService => autoService.Bookings)
                    .HasForeignKey(booking => booking.AutoServiceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BookingGuestVehicle>(entity =>
            {
                entity.ToTable("BookingGuestVehicles");

                entity.HasKey(vehicle => vehicle.BookingId);
                entity.Property(vehicle => vehicle.BookingId).ValueGeneratedNever();
                entity.Property(vehicle => vehicle.Make).HasMaxLength(60).IsRequired();
                entity.Property(vehicle => vehicle.Model).HasMaxLength(60).IsRequired();
                entity.Property(vehicle => vehicle.LicensePlate).HasMaxLength(20).IsRequired();
                entity.Property(vehicle => vehicle.FuelType).HasConversion<string>().HasMaxLength(20).IsRequired();

                entity.HasOne<Booking>()
                    .WithOne(booking => booking.GuestVehicle)
                    .HasForeignKey<BookingGuestVehicle>(vehicle => vehicle.BookingId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<BlockedDate>(entity =>
            {
                entity.ToTable("BlockedDates");

                entity.HasKey(blockedDate => blockedDate.Id);

                entity.HasIndex(blockedDate => blockedDate.Date).IsUnique();

                entity.Property(blockedDate => blockedDate.Date).HasColumnType("date").IsRequired();
                entity.Property(blockedDate => blockedDate.Reason).HasMaxLength(200).IsRequired();
                entity.Property(blockedDate => blockedDate.CreatedAt).IsRequired();
            });

            modelBuilder.Entity<MaterialCategory>(entity =>
            {
                entity.ToTable("MaterialCategories");

                entity.HasKey(category => category.Id);
                entity.HasIndex(category => category.Name).IsUnique();

                entity.Property(category => category.Name).HasMaxLength(100).IsRequired();
            });

            modelBuilder.Entity<Material>(entity =>
            {
                entity.ToTable("Materials");

                entity.HasKey(material => material.Id);
                entity.HasIndex(material => new { material.MaterialCategoryId, material.Name })
                    .IsUnique()
                    .HasFilter("\"IsDeleted\" = false");

                entity.Property(material => material.Name).HasMaxLength(100).IsRequired();
                entity.Property(material => material.Unit).HasMaxLength(20).IsRequired();
                entity.Property(material => material.IsDeleted).IsRequired().HasDefaultValue(false);

                entity.HasOne(material => material.MaterialCategory)
                    .WithMany()
                    .HasForeignKey(material => material.MaterialCategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BookingMaterial>(entity =>
            {
                entity.ToTable("BookingMaterials", table =>
                    table.HasCheckConstraint("CK_BookingMaterials_Quantity", "\"Quantity\" BETWEEN 0.001 AND 9999999.999"));

                entity.HasKey(bookingMaterial => new { bookingMaterial.BookingId, bookingMaterial.MaterialId });

                entity.Property(bookingMaterial => bookingMaterial.Quantity).HasPrecision(10, 3).IsRequired();

                entity.HasOne(bookingMaterial => bookingMaterial.Booking)
                    .WithMany(booking => booking.BookingMaterials)
                    .HasForeignKey(bookingMaterial => bookingMaterial.BookingId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(bookingMaterial => bookingMaterial.Material)
                    .WithMany()
                    .HasForeignKey(bookingMaterial => bookingMaterial.MaterialId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MaterialStockEntry>(entity =>
            {
                entity.ToTable("MaterialStockEntries", table =>
                    table.HasCheckConstraint(
                        "CK_MaterialStockEntries_Operation",
                        """
                        "Quantity" <> 'NaN'::numeric
                        AND (("Type" = 'Receipt' AND "Quantity" > 0)
                        OR ("Type" = 'Adjustment' AND "Note" IS NOT NULL AND length(btrim("Note")) > 0))
                        """));

                entity.HasKey(entry => entry.Id);
                entity.Property(entry => entry.Id).ValueGeneratedNever();
                entity.HasIndex(entry => new { entry.MaterialId, entry.CreatedAt });

                entity.Property(entry => entry.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
                entity.Property(entry => entry.Quantity).HasPrecision(18, 3).IsRequired();
                entity.Property(entry => entry.Note).HasMaxLength(250);
                entity.Property(entry => entry.CreatedAt).IsRequired();

                entity.HasOne(entry => entry.Material)
                    .WithMany()
                    .HasForeignKey(entry => entry.MaterialId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(entry => entry.Administrator)
                    .WithMany()
                    .HasForeignKey(entry => entry.AdministratorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

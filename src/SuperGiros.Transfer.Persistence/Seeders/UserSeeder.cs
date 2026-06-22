using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperGiros.Transfer.Domain.Entities;
using SuperGiros.Transfer.Domain.Enums;
using System;

namespace SuperGiros.Transfer.Persistence.Seeders
{
    public class UserSeeder : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            // Estos hashes estáticos (const) son la forma correcta para evitar 
            // que EF Core genere una migración nueva en cada compilación.

            // Hash equivalente a: "admin123"
            const string adminHash = "$2a$11$iq30d.w1ZCDg2LU3VtpisuCG7kaLbFNE8nmiSLHZB5r3GSM3HpSBC";

            // Hash equivalente a: "user123"
            const string userHash = "$2a$11$dfmFjF0uGcwaG5N/t9uzneSBeVA5cgCY6K1onyHqo5mHgUcXSrR2K";

            builder.HasData(
                new User
                {
                    Id = 1,
                    Username = "44159633", // <-- Pon tu DNI real aquí
                    PasswordHash = adminHash,
                    Role = "Admin",
                    State = State.Activo,
                    Created = new DateTime(2026, 5, 3), // O usa DateTime.UtcNow
                    CreatedBy = "System"
                },
                new User
                {
                    Id = 2,
                    Username = "60588664", // <-- DNI del cajero de prueba
                    PasswordHash = userHash,
                    Role = "User", // <-- Cambiado de "Usuario" a "User" para que haga match con el Enum
                    State = State.Activo,
                    Created = new DateTime(2026, 5, 3),
                    CreatedBy = "System"
                }
            );
        }
    }
}
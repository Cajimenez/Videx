using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Videx.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedDefaultZones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create a default "Camara 1" zone for every existing active store location
            //    that doesn't already have one. NEWID() gives each row a unique PK.
            migrationBuilder.Sql(@"
                INSERT INTO Zones (Id, Name, Description, IsActive, StoreLocationId, CreatedAt, UpdatedAt, IsDeleted)
                SELECT
                    NEWID(),
                    N'Camara 1',
                    N'Zona principal',
                    1,
                    sl.Id,
                    GETUTCDATE(),
                    GETUTCDATE(),
                    0
                FROM StoreLocations sl
                WHERE sl.IsDeleted = 0
                  AND NOT EXISTS (
                      SELECT 1 FROM Zones z
                      WHERE z.StoreLocationId = sl.Id
                        AND z.Name = N'Camara 1'
                        AND z.IsDeleted = 0
                  );
            ");

            // 2. Assign every existing video (that has a location but no zone yet)
            //    to the 'Camara 1' zone of its location.
            migrationBuilder.Sql(@"
                UPDATE v
                SET
                    v.ZoneId    = z.Id,
                    v.UpdatedAt = GETUTCDATE()
                FROM Videos v
                INNER JOIN Zones z
                    ON z.StoreLocationId = v.StoreLocationId
                   AND z.Name            = N'Camara 1'
                   AND z.IsDeleted       = 0
                WHERE v.IsDeleted       = 0
                  AND v.ZoneId          IS NULL
                  AND v.StoreLocationId IS NOT NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove zone assignments from videos that were seeded
            migrationBuilder.Sql(@"
                UPDATE v
                SET v.ZoneId = NULL, v.UpdatedAt = GETUTCDATE()
                FROM Videos v
                INNER JOIN Zones z ON z.Id = v.ZoneId AND z.Name = N'Camara 1'
                WHERE v.IsDeleted = 0;
            ");

            // Remove the seeded 'Camara 1' zones
            migrationBuilder.Sql(@"
                DELETE FROM Zones WHERE Name = N'Camara 1' AND IsDeleted = 0;
            ");
        }
    }
}

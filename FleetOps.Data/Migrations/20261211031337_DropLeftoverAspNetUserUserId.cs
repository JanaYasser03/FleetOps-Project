using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetOps.Migrations
{
    /// <inheritdoc />
    public partial class DropLeftoverAspNetUserUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Migration 20261210202801 drops AspNetUsers.UserId, but a database whose
            // migration history recorded it without the column ever going away still has
            // "UserId int NOT NULL", and the Identity seeder then fails with
            // "Cannot insert the value NULL into column 'UserId'". Every statement here is
            // guarded, so it is a no-op on a database that is already correct.
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[FK_Customer_AspNetUsers_UserId]', N'F') IS NOT NULL
                    ALTER TABLE [Customer] DROP CONSTRAINT [FK_Customer_AspNetUsers_UserId];

                IF OBJECT_ID(N'[FK_Driver_AspNetUsers_UserId]', N'F') IS NOT NULL
                    ALTER TABLE [Driver] DROP CONSTRAINT [FK_Driver_AspNetUsers_UserId];

                IF COL_LENGTH(N'AspNetUsers', N'UserId') IS NOT NULL
                BEGIN
                    DECLARE @defaultConstraint sysname;
                    SELECT @defaultConstraint = QUOTENAME(dc.name)
                    FROM sys.default_constraints AS dc
                    WHERE dc.parent_object_id = OBJECT_ID(N'[AspNetUsers]')
                      AND dc.parent_column_id = COLUMNPROPERTY(OBJECT_ID(N'[AspNetUsers]'), N'UserId', 'ColumnId');

                    IF @defaultConstraint IS NOT NULL
                        EXEC(N'ALTER TABLE [AspNetUsers] DROP CONSTRAINT ' + @defaultConstraint);

                    DECLARE @indexName sysname;
                    SELECT @indexName = QUOTENAME(i.name)
                    FROM sys.indexes AS i
                    WHERE i.object_id = OBJECT_ID(N'[AspNetUsers]')
                      AND i.name IS NOT NULL
                      AND EXISTS (
                          SELECT 1
                          FROM sys.index_columns AS ic
                          INNER JOIN sys.columns AS c
                              ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                          WHERE ic.object_id = i.object_id
                            AND ic.index_id = i.index_id
                            AND c.name = N'UserId');

                    IF @indexName IS NOT NULL
                        EXEC(N'DROP INDEX ' + @indexName + N' ON [AspNetUsers]');

                    ALTER TABLE [AspNetUsers] DROP COLUMN [UserId];
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to restore: the column was unused and Identity never wrote it.
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zameel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClearAllListingsData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                UPDATE chatMessages SET listingId = NULL WHERE listingId IS NOT NULL;
                UPDATE comments SET parentCommentId = NULL WHERE parentCommentId IS NOT NULL;
                DELETE FROM comments;
                DELETE FROM listingReports;
                DELETE FROM reviews;
                DELETE FROM listingImages;
                DELETE FROM listingFaculties;
                DELETE FROM listingMajors;
                DELETE FROM listings;
                UPDATE users SET activeListingsCount = 0;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // One-way data cleanup migration
        }
    }
}

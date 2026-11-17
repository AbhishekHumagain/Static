using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Static.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnableNotificationChannelsByDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Data only — the columns already exist.
            //
            // Both flags were created as false and nothing ever turned them on, so no
            // account received live updates or notification email. The entity now
            // defaults them to true for new users; this brings existing users in line.
            //
            // It also resets anyone who switched a channel off on purpose. That is
            // accepted: the preference screen is days old, it showed every account as
            // "off" regardless of what the user wanted, and a wrongly re-enabled
            // channel is one click to turn off again.
            migrationBuilder.Sql(
                """
                UPDATE "User"
                SET "IsPushNotificationEnabled" = TRUE,
                    "IsEmailNotificationEnabled" = TRUE
                WHERE "IsPushNotificationEnabled" = FALSE
                   OR "IsEmailNotificationEnabled" = FALSE;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Deliberately empty. Which accounts were off before is not recorded, and
            // turning everyone's notifications back off would repeat the original fault.
        }
    }
}

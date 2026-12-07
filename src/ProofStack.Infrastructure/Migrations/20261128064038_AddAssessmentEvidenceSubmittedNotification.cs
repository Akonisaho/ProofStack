using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProofStack.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAssessmentEvidenceSubmittedNotification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_notification_notification_type_enum",
                table: "notifications");

            migrationBuilder.AddCheckConstraint(
                name: "ck_notification_notification_type_enum",
                table: "notifications",
                sql: "\"notification_type\" IN ('CompetencyVerified', 'CompetencyNotDemonstrated', 'RecruiterInterest', 'NewOpportunity', 'CultureFitInterviewInvite', 'JobOffer', 'AssessmentEvidenceSubmitted')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_notification_notification_type_enum",
                table: "notifications");

            migrationBuilder.AddCheckConstraint(
                name: "ck_notification_notification_type_enum",
                table: "notifications",
                sql: "\"notification_type\" IN ('CompetencyVerified', 'CompetencyNotDemonstrated', 'RecruiterInterest', 'NewOpportunity', 'CultureFitInterviewInvite', 'JobOffer')");
        }
    }
}

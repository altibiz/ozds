using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Ozds.Data.Entities.Enums;

#nullable disable

namespace Ozds.Data.Migrations
{
    /// <inheritdoc />
    public partial class TokensAdded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder
                .AlterDatabase()
                .Annotation("Npgsql:Enum:action_entity", "read,list,create,update,delete,restore,forget")
                .Annotation("Npgsql:Enum:aggregation_entity", "min,max,avg")
                .Annotation("Npgsql:Enum:audit_entity", "query,creation,modification,deletion,restoration,forgetting")
                .Annotation("Npgsql:Enum:category_entity", "all,messenger,messenger_push,audit,error,lifecycle")
                .Annotation("Npgsql:Enum:duplex_entity", "any,net,import,export")
                .Annotation("Npgsql:Enum:duration_entity", "second,minute,hour,day,week,month,year")
                .Annotation("Npgsql:Enum:interval_entity", "quarter_hour,day,month")
                .Annotation("Npgsql:Enum:level_entity", "trace,debug,info,warning,error,critical")
                .Annotation(
                    "Npgsql:Enum:measure_entity",
                    "current,voltage,active_power,reactive_power,apparent_power,active_energy,reactive_energy,apparent_energy"
                )
                .Annotation(
                    "Npgsql:Enum:order_of_magnitude_entity",
                    "giga,mega,kilo,hecto,deca,deci,centi,milli,micro,nano"
                )
                .Annotation("Npgsql:Enum:phase_entity", "l1,l2,l3")
                .Annotation(
                    "Npgsql:Enum:role_entity",
                    "operator_representative,location_representative,network_user_representative"
                )
                .Annotation("Npgsql:Enum:tariff_entity", "t0,t1,t2")
                .Annotation("Npgsql:Enum:token_purpose_entity", "password_reset,user_registration_invite")
                .Annotation(
                    "Npgsql:Enum:topic_entity",
                    "all,messenger,messenger_inactivity,meter,meter_inactivity,invalid_push,error,network_user_invoice_state"
                )
                .Annotation("Npgsql:PostgresExtension:timescaledb", ",,")
                .OldAnnotation("Npgsql:Enum:action_entity", "read,list,create,update,delete,restore,forget")
                .OldAnnotation("Npgsql:Enum:aggregation_entity", "min,max,avg")
                .OldAnnotation(
                    "Npgsql:Enum:audit_entity",
                    "query,creation,modification,deletion,restoration,forgetting"
                )
                .OldAnnotation("Npgsql:Enum:category_entity", "all,messenger,messenger_push,audit,error,lifecycle")
                .OldAnnotation("Npgsql:Enum:duplex_entity", "any,net,import,export")
                .OldAnnotation("Npgsql:Enum:duration_entity", "second,minute,hour,day,week,month,year")
                .OldAnnotation("Npgsql:Enum:interval_entity", "quarter_hour,day,month")
                .OldAnnotation("Npgsql:Enum:level_entity", "trace,debug,info,warning,error,critical")
                .OldAnnotation(
                    "Npgsql:Enum:measure_entity",
                    "current,voltage,active_power,reactive_power,apparent_power,active_energy,reactive_energy,apparent_energy"
                )
                .OldAnnotation(
                    "Npgsql:Enum:order_of_magnitude_entity",
                    "giga,mega,kilo,hecto,deca,deci,centi,milli,micro,nano"
                )
                .OldAnnotation("Npgsql:Enum:phase_entity", "l1,l2,l3")
                .OldAnnotation(
                    "Npgsql:Enum:role_entity",
                    "operator_representative,location_representative,network_user_representative"
                )
                .OldAnnotation("Npgsql:Enum:tariff_entity", "t0,t1,t2")
                .OldAnnotation(
                    "Npgsql:Enum:topic_entity",
                    "all,messenger,messenger_inactivity,meter,meter_inactivity,invalid_push,error,network_user_invoice_state"
                )
                .OldAnnotation("Npgsql:PostgresExtension:timescaledb", ",,");

            migrationBuilder.CreateTable(
                name: "tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    purpose = table.Column<TokenPurposeEntity>(type: "token_purpose_entity", nullable: false),
                    verifier_hash = table.Column<string>(type: "text", nullable: false),
                    account_id = table.Column<string>(type: "text", nullable: true),
                    normalized_email = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: true
                    ),
                    payload = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    expires_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    security_stamp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_tokens_users_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(name: "ix_tokens_account_id", table: "tokens", column: "account_id");

            migrationBuilder.CreateIndex(name: "ix_tokens_expires_on", table: "tokens", column: "expires_on");

            migrationBuilder.CreateIndex(
                name: "ix_tokens_normalized_email_purpose",
                table: "tokens",
                columns: new[] { "normalized_email", "purpose" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tokens");

            migrationBuilder
                .AlterDatabase()
                .Annotation("Npgsql:Enum:action_entity", "read,list,create,update,delete,restore,forget")
                .Annotation("Npgsql:Enum:aggregation_entity", "min,max,avg")
                .Annotation("Npgsql:Enum:audit_entity", "query,creation,modification,deletion,restoration,forgetting")
                .Annotation("Npgsql:Enum:category_entity", "all,messenger,messenger_push,audit,error,lifecycle")
                .Annotation("Npgsql:Enum:duplex_entity", "any,net,import,export")
                .Annotation("Npgsql:Enum:duration_entity", "second,minute,hour,day,week,month,year")
                .Annotation("Npgsql:Enum:interval_entity", "quarter_hour,day,month")
                .Annotation("Npgsql:Enum:level_entity", "trace,debug,info,warning,error,critical")
                .Annotation(
                    "Npgsql:Enum:measure_entity",
                    "current,voltage,active_power,reactive_power,apparent_power,active_energy,reactive_energy,apparent_energy"
                )
                .Annotation(
                    "Npgsql:Enum:order_of_magnitude_entity",
                    "giga,mega,kilo,hecto,deca,deci,centi,milli,micro,nano"
                )
                .Annotation("Npgsql:Enum:phase_entity", "l1,l2,l3")
                .Annotation(
                    "Npgsql:Enum:role_entity",
                    "operator_representative,location_representative,network_user_representative"
                )
                .Annotation("Npgsql:Enum:tariff_entity", "t0,t1,t2")
                .Annotation(
                    "Npgsql:Enum:topic_entity",
                    "all,messenger,messenger_inactivity,meter,meter_inactivity,invalid_push,error,network_user_invoice_state"
                )
                .Annotation("Npgsql:PostgresExtension:timescaledb", ",,")
                .OldAnnotation("Npgsql:Enum:action_entity", "read,list,create,update,delete,restore,forget")
                .OldAnnotation("Npgsql:Enum:aggregation_entity", "min,max,avg")
                .OldAnnotation(
                    "Npgsql:Enum:audit_entity",
                    "query,creation,modification,deletion,restoration,forgetting"
                )
                .OldAnnotation("Npgsql:Enum:category_entity", "all,messenger,messenger_push,audit,error,lifecycle")
                .OldAnnotation("Npgsql:Enum:duplex_entity", "any,net,import,export")
                .OldAnnotation("Npgsql:Enum:duration_entity", "second,minute,hour,day,week,month,year")
                .OldAnnotation("Npgsql:Enum:interval_entity", "quarter_hour,day,month")
                .OldAnnotation("Npgsql:Enum:level_entity", "trace,debug,info,warning,error,critical")
                .OldAnnotation(
                    "Npgsql:Enum:measure_entity",
                    "current,voltage,active_power,reactive_power,apparent_power,active_energy,reactive_energy,apparent_energy"
                )
                .OldAnnotation(
                    "Npgsql:Enum:order_of_magnitude_entity",
                    "giga,mega,kilo,hecto,deca,deci,centi,milli,micro,nano"
                )
                .OldAnnotation("Npgsql:Enum:phase_entity", "l1,l2,l3")
                .OldAnnotation(
                    "Npgsql:Enum:role_entity",
                    "operator_representative,location_representative,network_user_representative"
                )
                .OldAnnotation("Npgsql:Enum:tariff_entity", "t0,t1,t2")
                .OldAnnotation("Npgsql:Enum:token_purpose_entity", "password_reset,user_registration_invite")
                .OldAnnotation(
                    "Npgsql:Enum:topic_entity",
                    "all,messenger,messenger_inactivity,meter,meter_inactivity,invalid_push,error,network_user_invoice_state"
                )
                .OldAnnotation("Npgsql:PostgresExtension:timescaledb", ",,");
        }
    }
}

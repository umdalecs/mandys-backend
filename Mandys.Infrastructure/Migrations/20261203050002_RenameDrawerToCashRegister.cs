using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Mandys.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameDrawerToCashRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "drawer_reconciliations");

            migrationBuilder.DropTable(
                name: "drawer_transactions");

            migrationBuilder.CreateTable(
                name: "cash_register_transactions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    order_id = table.Column<int>(type: "integer", nullable: true),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    amount_paid = table.Column<decimal>(type: "numeric", nullable: true),
                    change_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    notes = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cash_register_transactions", x => x.id);
                    table.ForeignKey(
                        name: "fk_cash_register_transactions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_register_transactions_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_register_transactions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cash_register_reconciliations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    performed_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    expected_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    counted_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    discrepancy = table.Column<decimal>(type: "numeric", nullable: false),
                    has_discrepancy = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    resolved_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    adjustment_transaction_id = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cash_register_reconciliations", x => x.id);
                    table.ForeignKey(
                        name: "fk_cash_register_reconciliations_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_register_reconciliations_cash_register_transactions_ad",
                        column: x => x.adjustment_transaction_id,
                        principalTable: "cash_register_transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_register_reconciliations_users_performed_by_user_id",
                        column: x => x.performed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_register_reconciliations_users_resolved_by_user_id",
                        column: x => x.resolved_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_register_reconciliations_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_adjustment_transaction_id",
                table: "cash_register_reconciliations",
                column: "adjustment_transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_branch_id",
                table: "cash_register_reconciliations",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_branch_id_user_id",
                table: "cash_register_reconciliations",
                columns: new[] { "branch_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_created_at",
                table: "cash_register_reconciliations",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_performed_by_user_id",
                table: "cash_register_reconciliations",
                column: "performed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_resolved_by_user_id",
                table: "cash_register_reconciliations",
                column: "resolved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_status",
                table: "cash_register_reconciliations",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_reconciliations_user_id",
                table: "cash_register_reconciliations",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_transactions_branch_id",
                table: "cash_register_transactions",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_transactions_branch_id_user_id",
                table: "cash_register_transactions",
                columns: new[] { "branch_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_transactions_created_at",
                table: "cash_register_transactions",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_transactions_order_id",
                table: "cash_register_transactions",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_transactions_type",
                table: "cash_register_transactions",
                column: "type");

            migrationBuilder.CreateIndex(
                name: "ix_cash_register_transactions_user_id",
                table: "cash_register_transactions",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_register_reconciliations");

            migrationBuilder.DropTable(
                name: "cash_register_transactions");

            migrationBuilder.CreateTable(
                name: "drawer_transactions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    order_id = table.Column<int>(type: "integer", nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    amount_paid = table.Column<decimal>(type: "numeric", nullable: true),
                    change_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    notes = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_drawer_transactions", x => x.id);
                    table.ForeignKey(
                        name: "fk_drawer_transactions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_drawer_transactions_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_drawer_transactions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "drawer_reconciliations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    adjustment_transaction_id = table.Column<int>(type: "integer", nullable: true),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    performed_by_user_id = table.Column<int>(type: "integer", nullable: false),
                    resolved_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    counted_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    discrepancy = table.Column<decimal>(type: "numeric", nullable: false),
                    expected_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    has_discrepancy = table.Column<bool>(type: "boolean", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_drawer_reconciliations", x => x.id);
                    table.ForeignKey(
                        name: "fk_drawer_reconciliations_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_drawer_reconciliations_drawer_transactions_adjustment_trans",
                        column: x => x.adjustment_transaction_id,
                        principalTable: "drawer_transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_drawer_reconciliations_users_performed_by_user_id",
                        column: x => x.performed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_drawer_reconciliations_users_resolved_by_user_id",
                        column: x => x.resolved_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_drawer_reconciliations_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_adjustment_transaction_id",
                table: "drawer_reconciliations",
                column: "adjustment_transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_branch_id",
                table: "drawer_reconciliations",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_branch_id_user_id",
                table: "drawer_reconciliations",
                columns: new[] { "branch_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_created_at",
                table: "drawer_reconciliations",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_performed_by_user_id",
                table: "drawer_reconciliations",
                column: "performed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_resolved_by_user_id",
                table: "drawer_reconciliations",
                column: "resolved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_status",
                table: "drawer_reconciliations",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_reconciliations_user_id",
                table: "drawer_reconciliations",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_transactions_branch_id",
                table: "drawer_transactions",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_transactions_branch_id_user_id",
                table: "drawer_transactions",
                columns: new[] { "branch_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_drawer_transactions_created_at",
                table: "drawer_transactions",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_transactions_order_id",
                table: "drawer_transactions",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_drawer_transactions_type",
                table: "drawer_transactions",
                column: "type");

            migrationBuilder.CreateIndex(
                name: "ix_drawer_transactions_user_id",
                table: "drawer_transactions",
                column: "user_id");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRM.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "product_groups",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    type = table.Column<string>(type: "TEXT", nullable: false),
                    unified_name = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    brand = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    model = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    sku = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, defaultValue: "шт"),
                    min_stock = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    is_archived = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    notes = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "datetime('now')"),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_groups", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bom_links",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    radio_group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    accessory_group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    quantity_per_kit = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1),
                    required = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bom_links", x => x.id);
                    table.ForeignKey(
                        name: "FK_bom_links_product_groups_accessory_group_id",
                        column: x => x.accessory_group_id,
                        principalTable: "product_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bom_links_product_groups_radio_group_id",
                        column: x => x.radio_group_id,
                        principalTable: "product_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventory",
                columns: table => new
                {
                    group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    on_hand = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    reserved = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory", x => x.group_id);
                    table.ForeignKey(
                        name: "FK_inventory_product_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "product_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_aliases",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    alias = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    normalized_alias = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    is_primary = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "datetime('now')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_aliases", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_aliases_product_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "product_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stock_transactions",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    qty_change = table.Column<int>(type: "INTEGER", nullable: false),
                    reference = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    comment = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "datetime('now')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_transactions", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_transactions_product_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "product_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_bom_links_accessory_group_id",
                table: "bom_links",
                column: "accessory_group_id");

            migrationBuilder.CreateIndex(
                name: "IX_bom_links_radio_group_id_accessory_group_id",
                table: "bom_links",
                columns: new[] { "radio_group_id", "accessory_group_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_aliases_group_id",
                table: "product_aliases",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_aliases_normalized_alias",
                table: "product_aliases",
                column: "normalized_alias",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_groups_is_archived",
                table: "product_groups",
                column: "is_archived");

            migrationBuilder.CreateIndex(
                name: "IX_product_groups_sku",
                table: "product_groups",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_groups_type",
                table: "product_groups",
                column: "type");

            migrationBuilder.CreateIndex(
                name: "IX_product_groups_unified_name",
                table: "product_groups",
                column: "unified_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_group_id",
                table: "stock_transactions",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_kind_created_at",
                table: "stock_transactions",
                columns: new[] { "kind", "created_at" });

            // CHECK constraints для product_groups
            migrationBuilder.Sql(@"
                CREATE TRIGGER check_product_type_insert
                BEFORE INSERT ON product_groups
                BEGIN
                    SELECT CASE
                        WHEN NEW.type NOT IN ('radio', 'accessory')
                        THEN RAISE(ABORT, 'Invalid product type')
                    END;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE TRIGGER check_product_type_update
                BEFORE UPDATE ON product_groups
                BEGIN
                    SELECT CASE
                        WHEN NEW.type NOT IN ('radio', 'accessory')
                        THEN RAISE(ABORT, 'Invalid product type')
                    END;
                END;
            ");

            // CHECK constraints для inventory
            migrationBuilder.Sql(@"
                CREATE TRIGGER check_inventory_on_hand_insert
                BEFORE INSERT ON inventory
                BEGIN
                    SELECT CASE
                        WHEN NEW.on_hand < 0
                        THEN RAISE(ABORT, 'on_hand must be >= 0')
                    END;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE TRIGGER check_inventory_on_hand_update
                BEFORE UPDATE ON inventory
                BEGIN
                    SELECT CASE
                        WHEN NEW.on_hand < 0
                        THEN RAISE(ABORT, 'on_hand must be >= 0')
                    END;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE TRIGGER check_inventory_reserved_insert
                BEFORE INSERT ON inventory
                BEGIN
                    SELECT CASE
                        WHEN NEW.reserved < 0
                        THEN RAISE(ABORT, 'reserved must be >= 0')
                    END;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE TRIGGER check_inventory_reserved_update
                BEFORE UPDATE ON inventory
                BEGIN
                    SELECT CASE
                        WHEN NEW.reserved < 0
                        THEN RAISE(ABORT, 'reserved must be >= 0')
                    END;
                END;
            ");

            // CHECK constraints для bom_links
            migrationBuilder.Sql(@"
                CREATE TRIGGER check_bom_quantity_insert
                BEFORE INSERT ON bom_links
                BEGIN
                    SELECT CASE
                        WHEN NEW.quantity_per_kit < 1
                        THEN RAISE(ABORT, 'quantity_per_kit must be >= 1')
                    END;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE TRIGGER check_bom_quantity_update
                BEFORE UPDATE ON bom_links
                BEGIN
                    SELECT CASE
                        WHEN NEW.quantity_per_kit < 1
                        THEN RAISE(ABORT, 'quantity_per_kit must be >= 1')
                    END;
                END;
            ");

            // CHECK constraint для stock_transactions (kind validation)
            migrationBuilder.Sql(@"
                CREATE TRIGGER check_transaction_kind_insert
                BEFORE INSERT ON stock_transactions
                BEGIN
                    SELECT CASE
                        WHEN NEW.kind NOT IN ('IN', 'OUT', 'ADJUST', 'RESERVE', 'RELEASE')
                        THEN RAISE(ABORT, 'Invalid transaction kind')
                    END;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE TRIGGER check_transaction_kind_update
                BEFORE UPDATE ON stock_transactions
                BEGIN
                    SELECT CASE
                        WHEN NEW.kind NOT IN ('IN', 'OUT', 'ADJUST', 'RESERVE', 'RELEASE')
                        THEN RAISE(ABORT, 'Invalid transaction kind')
                    END;
                END;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bom_links");

            migrationBuilder.DropTable(
                name: "inventory");

            migrationBuilder.DropTable(
                name: "product_aliases");

            migrationBuilder.DropTable(
                name: "stock_transactions");

            migrationBuilder.DropTable(
                name: "product_groups");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfrastructureExplorer.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialObjectCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TargetType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DetailsRedacted = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "object_types",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AllowedParentTypeKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_object_types", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "relationship_types",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    AllowedSourceTypeKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    AllowedTargetTypeKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    DefaultFlowCategory = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsDirected = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_relationship_types", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "workspaces",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    DefaultClassification = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workspaces", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "catalog_objects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ObjectTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentObjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    OwnerTeam = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Environment = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Classification = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Lifecycle = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SensitiveEndpoint = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    SensitiveNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    AttributesJson = table.Column<string>(type: "jsonb", nullable: false),
                    RowVersion = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_objects", x => x.Id);
                    table.CheckConstraint("ck_catalog_objects_no_self_parent", "\"ParentObjectId\" IS NULL OR \"ParentObjectId\" <> \"Id\"");
                    table.ForeignKey(
                        name: "FK_catalog_objects_catalog_objects_ParentObjectId",
                        column: x => x.ParentObjectId,
                        principalTable: "catalog_objects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_objects_object_types_ObjectTypeId",
                        column: x => x.ObjectTypeId,
                        principalTable: "object_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_objects_workspaces_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "catalog_relationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Protocol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ChannelOrPort = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Criticality = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Classification = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SensitiveDetails = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Lifecycle = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RowVersion = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_relationships", x => x.Id);
                    table.CheckConstraint("ck_catalog_relationships_no_self_loop", "\"SourceObjectId\" <> \"TargetObjectId\"");
                    table.ForeignKey(
                        name: "FK_catalog_relationships_catalog_objects_SourceObjectId",
                        column: x => x.SourceObjectId,
                        principalTable: "catalog_objects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_relationships_catalog_objects_TargetObjectId",
                        column: x => x.TargetObjectId,
                        principalTable: "catalog_objects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_relationships_relationship_types_RelationshipTypeId",
                        column: x => x.RelationshipTypeId,
                        principalTable: "relationship_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_catalog_relationships_workspaces_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "object_reuse_grants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetWorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    GrantedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_object_reuse_grants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_object_reuse_grants_catalog_objects_ObjectId",
                        column: x => x.ObjectId,
                        principalTable: "catalog_objects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_object_reuse_grants_workspaces_TargetWorkspaceId",
                        column: x => x.TargetWorkspaceId,
                        principalTable: "workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_audit_events_OccurredAtUtc",
                table: "audit_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_objects_ObjectKey",
                table: "catalog_objects",
                column: "ObjectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_catalog_objects_ObjectTypeId",
                table: "catalog_objects",
                column: "ObjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_objects_ParentObjectId",
                table: "catalog_objects",
                column: "ParentObjectId");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_objects_WorkspaceId_Lifecycle",
                table: "catalog_objects",
                columns: new[] { "WorkspaceId", "Lifecycle" });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_relationships_RelationshipKey",
                table: "catalog_relationships",
                column: "RelationshipKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_catalog_relationships_RelationshipTypeId",
                table: "catalog_relationships",
                column: "RelationshipTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_relationships_SourceObjectId",
                table: "catalog_relationships",
                column: "SourceObjectId");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_relationships_TargetObjectId",
                table: "catalog_relationships",
                column: "TargetObjectId");

            migrationBuilder.CreateIndex(
                name: "IX_catalog_relationships_WorkspaceId",
                table: "catalog_relationships",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_object_reuse_grants_ObjectId_TargetWorkspaceId",
                table: "object_reuse_grants",
                columns: new[] { "ObjectId", "TargetWorkspaceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_object_reuse_grants_TargetWorkspaceId",
                table: "object_reuse_grants",
                column: "TargetWorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_object_types_Key",
                table: "object_types",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_relationship_types_Key",
                table: "relationship_types",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workspaces_Key",
                table: "workspaces",
                column: "Key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_events");

            migrationBuilder.DropTable(
                name: "catalog_relationships");

            migrationBuilder.DropTable(
                name: "object_reuse_grants");

            migrationBuilder.DropTable(
                name: "relationship_types");

            migrationBuilder.DropTable(
                name: "catalog_objects");

            migrationBuilder.DropTable(
                name: "object_types");

            migrationBuilder.DropTable(
                name: "workspaces");
        }
    }
}

using System;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditActionLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditActionLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BuiltInFieldLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuiltInFieldLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BuiltInRoleLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuiltInRoleLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Churches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    TimelineMonths = table.Column<int>(type: "integer", nullable: false),
                    ImportReminderDays = table.Column<int>(type: "integer", nullable: false),
                    NotesEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    FineTuning_CircumstanceReviewLeadDays = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_ContinuityWindowConnections = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_DueSoonFewestDays = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_DueSoonMostDays = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_DueSoonSharePercent = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_InsightsLittleLatePercent = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_InsightsMinimumConnectionsWithMood = table.Column<int>(type: "integer", nullable: false),
                    FineTuning_SmallSetMostCaregivers = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Churches", x => x.Id);
                    table.CheckConstraint("CK_Churches_CircumstanceReviewLeadDays", "\"FineTuning_CircumstanceReviewLeadDays\" BETWEEN 0 AND 60");
                    table.CheckConstraint("CK_Churches_ContinuityWindowConnections", "\"FineTuning_ContinuityWindowConnections\" BETWEEN 3 AND 3");
                    table.CheckConstraint("CK_Churches_DueSoonDaysInOrder", "\"FineTuning_DueSoonFewestDays\" <= \"FineTuning_DueSoonMostDays\"");
                    table.CheckConstraint("CK_Churches_DueSoonFewestDays", "\"FineTuning_DueSoonFewestDays\" BETWEEN 0 AND 14");
                    table.CheckConstraint("CK_Churches_DueSoonMostDays", "\"FineTuning_DueSoonMostDays\" BETWEEN 7 AND 90");
                    table.CheckConstraint("CK_Churches_DueSoonSharePercent", "\"FineTuning_DueSoonSharePercent\" BETWEEN 5 AND 50 AND (\"FineTuning_DueSoonSharePercent\" - 5) % 5 = 0");
                    table.CheckConstraint("CK_Churches_ImportReminderDays", "\"ImportReminderDays\" > 0");
                    table.CheckConstraint("CK_Churches_InsightsLittleLatePercent", "\"FineTuning_InsightsLittleLatePercent\" BETWEEN 10 AND 200 AND (\"FineTuning_InsightsLittleLatePercent\" - 10) % 10 = 0");
                    table.CheckConstraint("CK_Churches_InsightsMinimumConnectionsWithMood", "\"FineTuning_InsightsMinimumConnectionsWithMood\" BETWEEN 5 AND 200");
                    table.CheckConstraint("CK_Churches_SmallSetMostCaregivers", "\"FineTuning_SmallSetMostCaregivers\" BETWEEN 2 AND 6");
                    table.CheckConstraint("CK_Churches_TimelineMonths", "\"TimelineMonths\" IN (6, 12, 18, 24)");
                });

            migrationBuilder.CreateTable(
                name: "ContinuityLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContinuityLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldDataTypeLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldDataTypeLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportFlagReasonLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportFlagReasonLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KindColorLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KindColorLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KindPictureLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KindPictureLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutcomeLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutcomeLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PreferenceKindLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreferenceKindLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StandardImportFieldLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StandardImportFieldLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TeamTypeLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamTypeLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UnitLookup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitLookup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    RecordType = table.Column<string>(type: "text", nullable: false),
                    RecordId = table.Column<int>(type: "integer", nullable: false),
                    LoginId = table.Column<int>(type: "integer", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditEntries_AuditActionLookup_Action",
                        column: x => x.Action,
                        principalTable: "AuditActionLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AuditEntries_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CircumstanceTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsTemporary = table.Column<bool>(type: "boolean", nullable: false),
                    DefaultReviewDays = table.Column<int>(type: "integer", nullable: true),
                    IsSensitive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CircumstanceTypes", x => x.Id);
                    table.CheckConstraint("CK_CircumstanceTypes_ReviewDaysOnlyWhenTemporary", "\"IsTemporary\" OR \"DefaultReviewDays\" IS NULL");
                    table.ForeignKey(
                        name: "FK_CircumstanceTypes_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Households",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Address = table.Column<string>(type: "text", nullable: true),
                    SourceHouseholdKey = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Households", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Households_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MembershipStatuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CountsAsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MembershipStatuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MembershipStatuses_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MoodAnchors",
                columns: table => new
                {
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Face = table.Column<int>(type: "integer", nullable: false),
                    Phrase = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoodAnchors", x => new { x.ChurchId, x.Face });
                    table.CheckConstraint("CK_MoodAnchors_Face", "\"Face\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_MoodAnchors_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reasons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsSensitive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reasons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reasons_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    BuiltIn = table.Column<int>(type: "integer", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Roles_BuiltInRoleLookup_BuiltIn",
                        column: x => x.BuiltIn,
                        principalTable: "BuiltInRoleLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Roles_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SourceSystems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceSystems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SourceSystems_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UncoveredCounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UncoveredCounts", x => x.Id);
                    table.CheckConstraint("CK_UncoveredCounts_Count", "\"Count\" >= 0");
                    table.CheckConstraint("CK_UncoveredCounts_Month", "EXTRACT(DAY FROM \"Month\") = 1");
                    table.ForeignKey(
                        name: "FK_UncoveredCounts_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    DataType = table.Column<int>(type: "integer", nullable: false),
                    SourceColumnName = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomFieldDefinitions_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomFieldDefinitions_CustomFieldDataTypeLookup_DataType",
                        column: x => x.DataType,
                        principalTable: "CustomFieldDataTypeLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kinds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Picture = table.Column<int>(type: "integer", nullable: false),
                    Color = table.Column<int>(type: "integer", nullable: false),
                    OffersMood = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kinds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kinds_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Kinds_KindColorLookup_Color",
                        column: x => x.Color,
                        principalTable: "KindColorLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Kinds_KindPictureLookup_Picture",
                        column: x => x.Picture,
                        principalTable: "KindPictureLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                columns: table => new
                {
                    RoleId = table.Column<int>(type: "integer", nullable: false),
                    Permission = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.Permission });
                    table.ForeignKey(
                        name: "FK_RolePermissions_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolePermissions_PermissionLookup_Permission",
                        column: x => x.Permission,
                        principalTable: "PermissionLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolePermissions_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Persons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    FirstName = table.Column<string>(type: "text", nullable: false),
                    LastName = table.Column<string>(type: "text", nullable: false),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    SourceSystemId = table.Column<int>(type: "integer", nullable: false),
                    SourcePersonId = table.Column<string>(type: "text", nullable: false),
                    HouseholdId = table.Column<int>(type: "integer", nullable: false),
                    MembershipStatusId = table.Column<int>(type: "integer", nullable: false),
                    MembershipStatusSetOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Persons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Persons_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Persons_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Persons_MembershipStatuses_MembershipStatusId",
                        column: x => x.MembershipStatusId,
                        principalTable: "MembershipStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Persons_SourceSystems_SourceSystemId",
                        column: x => x.SourceSystemId,
                        principalTable: "SourceSystems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FieldPrivacies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    BuiltInField = table.Column<int>(type: "integer", nullable: true),
                    CustomFieldDefinitionId = table.Column<int>(type: "integer", nullable: true),
                    MayPrint = table.Column<bool>(type: "boolean", nullable: false),
                    TeamCoordinatorSees = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldPrivacies", x => x.Id);
                    table.CheckConstraint("CK_FieldPrivacies_OneFieldOnly", "(\"BuiltInField\" IS NULL) <> (\"CustomFieldDefinitionId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_FieldPrivacies_BuiltInFieldLookup_BuiltInField",
                        column: x => x.BuiltInField,
                        principalTable: "BuiltInFieldLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FieldPrivacies_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FieldPrivacies_CustomFieldDefinitions_CustomFieldDefinition~",
                        column: x => x.CustomFieldDefinitionId,
                        principalTable: "CustomFieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportColumnMappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    SourceSystemId = table.Column<int>(type: "integer", nullable: false),
                    ColumnName = table.Column<string>(type: "text", nullable: false),
                    StandardField = table.Column<int>(type: "integer", nullable: true),
                    CustomFieldDefinitionId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportColumnMappings", x => x.Id);
                    table.CheckConstraint("CK_ImportColumnMappings_OneTarget", "(\"StandardField\" IS NULL) <> (\"CustomFieldDefinitionId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_ImportColumnMappings_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportColumnMappings_CustomFieldDefinitions_CustomFieldDefi~",
                        column: x => x.CustomFieldDefinitionId,
                        principalTable: "CustomFieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportColumnMappings_SourceSystems_SourceSystemId",
                        column: x => x.SourceSystemId,
                        principalTable: "SourceSystems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportColumnMappings_StandardImportFieldLookup_StandardField",
                        column: x => x.StandardField,
                        principalTable: "StandardImportFieldLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Circumstances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    CircumstanceTypeId = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReviewDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Circumstances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Circumstances_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Circumstances_CircumstanceTypes_CircumstanceTypeId",
                        column: x => x.CircumstanceTypeId,
                        principalTable: "CircumstanceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Circumstances_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldValues",
                columns: table => new
                {
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    CustomFieldDefinitionId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldValues", x => new { x.PersonId, x.CustomFieldDefinitionId });
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_CustomFieldDefinitions_CustomFieldDefinit~",
                        column: x => x.CustomFieldDefinitionId,
                        principalTable: "CustomFieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Logins",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    RoleId = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<int>(type: "integer", nullable: true),
                    InvitedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    InvitedByLoginId = table.Column<int>(type: "integer", nullable: true),
                    LastSignedInAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Logins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Logins_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Logins_Logins_InvitedByLoginId",
                        column: x => x.InvitedByLoginId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Logins_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Logins_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Preferences",
                columns: table => new
                {
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    NamedCaregiverId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Preferences", x => x.PersonId);
                    table.CheckConstraint("CK_Preferences_NamedCaregiverOnlyWithThatKind", "(\"Kind\" = 3) = (\"NamedCaregiverId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Preferences_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Preferences_Persons_NamedCaregiverId",
                        column: x => x.NamedCaregiverId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Preferences_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Preferences_PreferenceKindLookup_Kind",
                        column: x => x.Kind,
                        principalTable: "PreferenceKindLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Teams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    CoordinatorId = table.Column<int>(type: "integer", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Teams_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Teams_Persons_CoordinatorId",
                        column: x => x.CoordinatorId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Teams_TeamTypeLookup_Type",
                        column: x => x.Type,
                        principalTable: "TeamTypeLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FieldPrivacyRoles",
                columns: table => new
                {
                    FieldPrivacyId = table.Column<int>(type: "integer", nullable: false),
                    RoleId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldPrivacyRoles", x => new { x.FieldPrivacyId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_FieldPrivacyRoles_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FieldPrivacyRoles_FieldPrivacies_FieldPrivacyId",
                        column: x => x.FieldPrivacyId,
                        principalTable: "FieldPrivacies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FieldPrivacyRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    SourceSystemId = table.Column<int>(type: "integer", nullable: false),
                    RanAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RanByLoginId = table.Column<int>(type: "integer", nullable: false),
                    NewCount = table.Column<int>(type: "integer", nullable: false),
                    ChangedCount = table.Column<int>(type: "integer", nullable: false),
                    NoLongerPresentCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportRuns_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportRuns_Logins_RanByLoginId",
                        column: x => x.RanByLoginId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportRuns_SourceSystems_SourceSystemId",
                        column: x => x.SourceSystemId,
                        principalTable: "SourceSystems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoginClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoginClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoginClaims_Logins_UserId",
                        column: x => x.UserId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoginExternalLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoginExternalLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_LoginExternalLogins_Logins_UserId",
                        column: x => x.UserId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoginTokens",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoginTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_LoginTokens_Logins_UserId",
                        column: x => x.UserId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Needs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    TeamId = table.Column<int>(type: "integer", nullable: false),
                    ReasonId = table.Column<int>(type: "integer", nullable: false),
                    Text = table.Column<string>(type: "text", nullable: false),
                    RaisedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    RaisedByLoginId = table.Column<int>(type: "integer", nullable: false),
                    ClosedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ClosedByLoginId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Needs", x => x.Id);
                    table.UniqueConstraint("AK_Needs_Id_TeamId", x => new { x.Id, x.TeamId });
                    table.CheckConstraint("CK_Needs_ClosedOnAndByTogether", "(\"ClosedOn\" IS NULL) = (\"ClosedByLoginId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_Needs_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Needs_Logins_ClosedByLoginId",
                        column: x => x.ClosedByLoginId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Needs_Logins_RaisedByLoginId",
                        column: x => x.RaisedByLoginId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Needs_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Needs_Reasons_ReasonId",
                        column: x => x.ReasonId,
                        principalTable: "Reasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Needs_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Rules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    TeamId = table.Column<int>(type: "integer", nullable: false),
                    Unit = table.Column<int>(type: "integer", nullable: false),
                    Continuity = table.Column<int>(type: "integer", nullable: false),
                    IntervalDays = table.Column<int>(type: "integer", nullable: false),
                    TookEffectOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rules", x => x.Id);
                    table.CheckConstraint("CK_Rules_IntervalDays", "\"IntervalDays\" > 0");
                    table.ForeignKey(
                        name: "FK_Rules_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rules_ContinuityLookup_Continuity",
                        column: x => x.Continuity,
                        principalTable: "ContinuityLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rules_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rules_UnitLookup_Unit",
                        column: x => x.Unit,
                        principalTable: "UnitLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeamCaregivers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    TeamId = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamCaregivers", x => x.Id);
                    table.UniqueConstraint("AK_TeamCaregivers_TeamId_PersonId", x => new { x.TeamId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_TeamCaregivers_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamCaregivers_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamCaregivers_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportFlags",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    ImportRunId = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ClearedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportFlags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportFlags_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportFlags_ImportFlagReasonLookup_Reason",
                        column: x => x.Reason,
                        principalTable: "ImportFlagReasonLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportFlags_ImportRuns_ImportRunId",
                        column: x => x.ImportRunId,
                        principalTable: "ImportRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportFlags_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Connections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    CaregiverId = table.Column<int>(type: "integer", nullable: false),
                    KindId = table.Column<int>(type: "integer", nullable: false),
                    ReasonId = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<int>(type: "integer", nullable: false),
                    TeamId = table.Column<int>(type: "integer", nullable: false),
                    ArrivalFace = table.Column<int>(type: "integer", nullable: true),
                    DepartureFace = table.Column<int>(type: "integer", nullable: true),
                    MoodEnteredByCaregiver = table.Column<bool>(type: "boolean", nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    NeedId = table.Column<int>(type: "integer", nullable: true),
                    LoggedByLoginId = table.Column<int>(type: "integer", nullable: false),
                    LoggedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Connections", x => x.Id);
                    table.CheckConstraint("CK_Connections_ArrivalFace", "\"ArrivalFace\" IS NULL OR \"ArrivalFace\" BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Connections_DepartureFace", "\"DepartureFace\" IS NULL OR \"DepartureFace\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_Connections_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_Kinds_KindId",
                        column: x => x.KindId,
                        principalTable: "Kinds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_Logins_LoggedByLoginId",
                        column: x => x.LoggedByLoginId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_Needs_NeedId",
                        column: x => x.NeedId,
                        principalTable: "Needs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_OutcomeLookup_Outcome",
                        column: x => x.Outcome,
                        principalTable: "OutcomeLookup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_Persons_CaregiverId",
                        column: x => x.CaregiverId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_Reasons_ReasonId",
                        column: x => x.ReasonId,
                        principalTable: "Reasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Connections_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    CaregiverId = table.Column<int>(type: "integer", nullable: false),
                    RuleId = table.Column<int>(type: "integer", nullable: true),
                    PersonId = table.Column<int>(type: "integer", nullable: true),
                    HouseholdId = table.Column<int>(type: "integer", nullable: true),
                    NeedId = table.Column<int>(type: "integer", nullable: true),
                    MadeOn = table.Column<DateOnly>(type: "date", nullable: false),
                    MadeByLoginId = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.CheckConstraint("CK_Assignments_ForNeedOrForRule", "(\"NeedId\" IS NOT NULL AND \"RuleId\" IS NULL AND \"PersonId\" IS NULL AND \"HouseholdId\" IS NULL) OR (\"NeedId\" IS NULL AND \"RuleId\" IS NOT NULL AND (\"PersonId\" IS NULL) <> (\"HouseholdId\" IS NULL))");
                    table.ForeignKey(
                        name: "FK_Assignments_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Logins_MadeByLoginId",
                        column: x => x.MadeByLoginId,
                        principalTable: "Logins",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Needs_NeedId",
                        column: x => x.NeedId,
                        principalTable: "Needs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Persons_CaregiverId",
                        column: x => x.CaregiverId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleAcceptedKinds",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "integer", nullable: false),
                    KindId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleAcceptedKinds", x => new { x.RuleId, x.KindId });
                    table.ForeignKey(
                        name: "FK_RuleAcceptedKinds_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleAcceptedKinds_Kinds_KindId",
                        column: x => x.KindId,
                        principalTable: "Kinds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleAcceptedKinds_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleAcceptedReasons",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "integer", nullable: false),
                    ReasonId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleAcceptedReasons", x => new { x.RuleId, x.ReasonId });
                    table.ForeignKey(
                        name: "FK_RuleAcceptedReasons_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleAcceptedReasons_Reasons_ReasonId",
                        column: x => x.ReasonId,
                        principalTable: "Reasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleAcceptedReasons_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleCoverageCounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    RuleId = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    CoveredCount = table.Column<int>(type: "integer", nullable: false),
                    CurrentCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleCoverageCounts", x => x.Id);
                    table.CheckConstraint("CK_RuleCoverageCounts_Counts", "\"CurrentCount\" >= 0 AND \"CoveredCount\" >= \"CurrentCount\"");
                    table.CheckConstraint("CK_RuleCoverageCounts_Month", "EXTRACT(DAY FROM \"Month\") = 1");
                    table.ForeignKey(
                        name: "FK_RuleCoverageCounts_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleCoverageCounts_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleCoveredCircumstanceTypes",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "integer", nullable: false),
                    CircumstanceTypeId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleCoveredCircumstanceTypes", x => new { x.RuleId, x.CircumstanceTypeId });
                    table.ForeignKey(
                        name: "FK_RuleCoveredCircumstanceTypes_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleCoveredCircumstanceTypes_CircumstanceTypes_Circumstance~",
                        column: x => x.CircumstanceTypeId,
                        principalTable: "CircumstanceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleCoveredCircumstanceTypes_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RuleCoveredMembershipStatuses",
                columns: table => new
                {
                    RuleId = table.Column<int>(type: "integer", nullable: false),
                    MembershipStatusId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RuleCoveredMembershipStatuses", x => new { x.RuleId, x.MembershipStatusId });
                    table.ForeignKey(
                        name: "FK_RuleCoveredMembershipStatuses_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleCoveredMembershipStatuses_MembershipStatuses_Membership~",
                        column: x => x.MembershipStatusId,
                        principalTable: "MembershipStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RuleCoveredMembershipStatuses_Rules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "Rules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StandingAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    TeamId = table.Column<int>(type: "integer", nullable: false),
                    CaregiverId = table.Column<int>(type: "integer", nullable: false),
                    HouseholdId = table.Column<int>(type: "integer", nullable: true),
                    PersonId = table.Column<int>(type: "integer", nullable: true),
                    BeganOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StandingAssignments", x => x.Id);
                    table.CheckConstraint("CK_StandingAssignments_HouseholdOrPerson", "(\"HouseholdId\" IS NULL) <> (\"PersonId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_StandingAssignments_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StandingAssignments_Households_HouseholdId",
                        column: x => x.HouseholdId,
                        principalTable: "Households",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StandingAssignments_Persons_CaregiverId",
                        column: x => x.CaregiverId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StandingAssignments_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StandingAssignments_TeamCaregivers_TeamId_CaregiverId",
                        columns: x => new { x.TeamId, x.CaregiverId },
                        principalTable: "TeamCaregivers",
                        principalColumns: new[] { "TeamId", "PersonId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StandingAssignments_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConnectionVisitees",
                columns: table => new
                {
                    ConnectionId = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<int>(type: "integer", nullable: false),
                    ChurchId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectionVisitees", x => new { x.ConnectionId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_ConnectionVisitees_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConnectionVisitees_Connections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "Connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConnectionVisitees_Persons_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AuditActionLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Added" },
                    { 2, "Changed" },
                    { 3, "Removed" }
                });

            migrationBuilder.InsertData(
                table: "BuiltInFieldLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Note" },
                    { 2, "Mood" },
                    { 3, "Reason" },
                    { 4, "Circumstance" },
                    { 5, "SensitiveItems" }
                });

            migrationBuilder.InsertData(
                table: "BuiltInRoleLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Admin" },
                    { 2, "Viewer" }
                });

            migrationBuilder.InsertData(
                table: "ContinuityLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "SameCaregiver" },
                    { 2, "SmallSet" },
                    { 3, "Rotate" },
                    { 4, "Any" }
                });

            migrationBuilder.InsertData(
                table: "CustomFieldDataTypeLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Text" },
                    { 2, "Number" },
                    { 3, "Date" },
                    { 4, "YesOrNo" }
                });

            migrationBuilder.InsertData(
                table: "ImportFlagReasonLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "NoLongerInSourceSystem" },
                    { 2, "ChangedInSourceSystem" }
                });

            migrationBuilder.InsertData(
                table: "KindColorLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Indigo" },
                    { 2, "Blue" },
                    { 3, "Rust" },
                    { 4, "Olive" }
                });

            migrationBuilder.InsertData(
                table: "KindPictureLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "House" },
                    { 2, "Phone" },
                    { 3, "Envelope" },
                    { 4, "SpeechBubble" }
                });

            migrationBuilder.InsertData(
                table: "OutcomeLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Completed" },
                    { 2, "Attempted" },
                    { 3, "Declined" }
                });

            migrationBuilder.InsertData(
                table: "PermissionLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "SeeCareLists" },
                    { 2, "SeeTimelines" },
                    { 3, "SeeInsights" },
                    { 4, "ChangeSettings" }
                });

            migrationBuilder.InsertData(
                table: "PreferenceKindLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "FamiliarCaregiver" },
                    { 2, "DifferentPeople" },
                    { 3, "NamedCaregiver" }
                });

            migrationBuilder.InsertData(
                table: "StandardImportFieldLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "SourcePersonId" },
                    { 2, "FirstName" },
                    { 3, "LastName" },
                    { 4, "Phone" },
                    { 5, "Email" },
                    { 6, "HouseholdKey" },
                    { 7, "HouseholdName" },
                    { 8, "Address" },
                    { 9, "MembershipStatus" }
                });

            migrationBuilder.InsertData(
                table: "TeamTypeLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Committee" },
                    { 2, "Standing" }
                });

            migrationBuilder.InsertData(
                table: "UnitLookup",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Person" },
                    { 2, "Household" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_CaregiverId",
                table: "Assignments",
                column: "CaregiverId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ChurchId",
                table: "Assignments",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_HouseholdId",
                table: "Assignments",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_MadeByLoginId",
                table: "Assignments",
                column: "MadeByLoginId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_NeedId",
                table: "Assignments",
                column: "NeedId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_PersonId",
                table: "Assignments",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_RuleId",
                table: "Assignments",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_Action",
                table: "AuditEntries",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_ChurchId_RecordType_RecordId",
                table: "AuditEntries",
                columns: new[] { "ChurchId", "RecordType", "RecordId" });

            migrationBuilder.CreateIndex(
                name: "IX_Circumstances_ChurchId",
                table: "Circumstances",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Circumstances_CircumstanceTypeId",
                table: "Circumstances",
                column: "CircumstanceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Circumstances_PersonId",
                table: "Circumstances",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_CircumstanceTypes_ChurchId",
                table: "CircumstanceTypes",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_CaregiverId_Date",
                table: "Connections",
                columns: new[] { "CaregiverId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_Connections_ChurchId",
                table: "Connections",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_KindId",
                table: "Connections",
                column: "KindId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_LoggedByLoginId",
                table: "Connections",
                column: "LoggedByLoginId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_NeedId",
                table: "Connections",
                column: "NeedId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_Outcome",
                table: "Connections",
                column: "Outcome");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_ReasonId",
                table: "Connections",
                column: "ReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_TeamId_Date",
                table: "Connections",
                columns: new[] { "TeamId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectionVisitees_ChurchId",
                table: "ConnectionVisitees",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectionVisitees_PersonId",
                table: "ConnectionVisitees",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldDefinitions_ChurchId",
                table: "CustomFieldDefinitions",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldDefinitions_DataType",
                table: "CustomFieldDefinitions",
                column: "DataType");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldValues_ChurchId",
                table: "CustomFieldValues",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldValues_CustomFieldDefinitionId",
                table: "CustomFieldValues",
                column: "CustomFieldDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldPrivacies_BuiltInField",
                table: "FieldPrivacies",
                column: "BuiltInField");

            migrationBuilder.CreateIndex(
                name: "IX_FieldPrivacies_ChurchId_BuiltInField",
                table: "FieldPrivacies",
                columns: new[] { "ChurchId", "BuiltInField" },
                unique: true,
                filter: "\"BuiltInField\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FieldPrivacies_CustomFieldDefinitionId",
                table: "FieldPrivacies",
                column: "CustomFieldDefinitionId",
                unique: true,
                filter: "\"CustomFieldDefinitionId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FieldPrivacyRoles_ChurchId",
                table: "FieldPrivacyRoles",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldPrivacyRoles_RoleId",
                table: "FieldPrivacyRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Households_ChurchId_SourceHouseholdKey",
                table: "Households",
                columns: new[] { "ChurchId", "SourceHouseholdKey" },
                unique: true,
                filter: "\"SourceHouseholdKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ImportColumnMappings_ChurchId",
                table: "ImportColumnMappings",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportColumnMappings_CustomFieldDefinitionId",
                table: "ImportColumnMappings",
                column: "CustomFieldDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportColumnMappings_SourceSystemId_ColumnName",
                table: "ImportColumnMappings",
                columns: new[] { "SourceSystemId", "ColumnName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportColumnMappings_StandardField",
                table: "ImportColumnMappings",
                column: "StandardField");

            migrationBuilder.CreateIndex(
                name: "IX_ImportFlags_ChurchId",
                table: "ImportFlags",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportFlags_ImportRunId",
                table: "ImportFlags",
                column: "ImportRunId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportFlags_PersonId",
                table: "ImportFlags",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportFlags_Reason",
                table: "ImportFlags",
                column: "Reason");

            migrationBuilder.CreateIndex(
                name: "IX_ImportRuns_ChurchId",
                table: "ImportRuns",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportRuns_RanByLoginId",
                table: "ImportRuns",
                column: "RanByLoginId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportRuns_SourceSystemId",
                table: "ImportRuns",
                column: "SourceSystemId");

            migrationBuilder.CreateIndex(
                name: "IX_Kinds_ChurchId",
                table: "Kinds",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Kinds_Color",
                table: "Kinds",
                column: "Color");

            migrationBuilder.CreateIndex(
                name: "IX_Kinds_Picture",
                table: "Kinds",
                column: "Picture");

            migrationBuilder.CreateIndex(
                name: "IX_LoginClaims_UserId",
                table: "LoginClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LoginExternalLogins_UserId",
                table: "LoginExternalLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "Logins",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Logins_InvitedByLoginId",
                table: "Logins",
                column: "InvitedByLoginId");

            migrationBuilder.CreateIndex(
                name: "IX_Logins_PersonId",
                table: "Logins",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Logins_RoleId",
                table: "Logins",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Logins",
                columns: new[] { "ChurchId", "NormalizedUserName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MembershipStatuses_ChurchId_Name",
                table: "MembershipStatuses",
                columns: new[] { "ChurchId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_Needs_ChurchId",
                table: "Needs",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Needs_ClosedByLoginId",
                table: "Needs",
                column: "ClosedByLoginId");

            migrationBuilder.CreateIndex(
                name: "IX_Needs_PersonId",
                table: "Needs",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Needs_RaisedByLoginId",
                table: "Needs",
                column: "RaisedByLoginId");

            migrationBuilder.CreateIndex(
                name: "IX_Needs_ReasonId",
                table: "Needs",
                column: "ReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_Needs_TeamId_PersonId",
                table: "Needs",
                columns: new[] { "TeamId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_Persons_ChurchId_SourceSystemId_SourcePersonId",
                table: "Persons",
                columns: new[] { "ChurchId", "SourceSystemId", "SourcePersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Persons_HouseholdId",
                table: "Persons",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_MembershipStatusId",
                table: "Persons",
                column: "MembershipStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_SourceSystemId",
                table: "Persons",
                column: "SourceSystemId");

            migrationBuilder.CreateIndex(
                name: "IX_Preferences_ChurchId",
                table: "Preferences",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Preferences_Kind",
                table: "Preferences",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_Preferences_NamedCaregiverId",
                table: "Preferences",
                column: "NamedCaregiverId");

            migrationBuilder.CreateIndex(
                name: "IX_Reasons_ChurchId",
                table: "Reasons",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_ChurchId",
                table: "RolePermissions",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_Permission",
                table: "RolePermissions",
                column: "Permission");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_BuiltIn",
                table: "Roles",
                column: "BuiltIn");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_ChurchId_Name",
                table: "Roles",
                columns: new[] { "ChurchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RuleAcceptedKinds_ChurchId",
                table: "RuleAcceptedKinds",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleAcceptedKinds_KindId",
                table: "RuleAcceptedKinds",
                column: "KindId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleAcceptedReasons_ChurchId",
                table: "RuleAcceptedReasons",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleAcceptedReasons_ReasonId",
                table: "RuleAcceptedReasons",
                column: "ReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleCoverageCounts_ChurchId",
                table: "RuleCoverageCounts",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleCoverageCounts_RuleId_Month",
                table: "RuleCoverageCounts",
                columns: new[] { "RuleId", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RuleCoveredCircumstanceTypes_ChurchId",
                table: "RuleCoveredCircumstanceTypes",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleCoveredCircumstanceTypes_CircumstanceTypeId",
                table: "RuleCoveredCircumstanceTypes",
                column: "CircumstanceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleCoveredMembershipStatuses_ChurchId",
                table: "RuleCoveredMembershipStatuses",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_RuleCoveredMembershipStatuses_MembershipStatusId",
                table: "RuleCoveredMembershipStatuses",
                column: "MembershipStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_ChurchId",
                table: "Rules",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Continuity",
                table: "Rules",
                column: "Continuity");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_TeamId",
                table: "Rules",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Unit",
                table: "Rules",
                column: "Unit");

            migrationBuilder.CreateIndex(
                name: "IX_SourceSystems_ChurchId",
                table: "SourceSystems",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_StandingAssignments_CaregiverId",
                table: "StandingAssignments",
                column: "CaregiverId");

            migrationBuilder.CreateIndex(
                name: "IX_StandingAssignments_ChurchId",
                table: "StandingAssignments",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_StandingAssignments_HouseholdId",
                table: "StandingAssignments",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_StandingAssignments_PersonId",
                table: "StandingAssignments",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_StandingAssignments_TeamId_CaregiverId",
                table: "StandingAssignments",
                columns: new[] { "TeamId", "CaregiverId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamCaregivers_ChurchId",
                table: "TeamCaregivers",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamCaregivers_PersonId",
                table: "TeamCaregivers",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamCaregivers_TeamId_PersonId",
                table: "TeamCaregivers",
                columns: new[] { "TeamId", "PersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_ChurchId",
                table: "Teams",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_CoordinatorId",
                table: "Teams",
                column: "CoordinatorId");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_Type",
                table: "Teams",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_UncoveredCounts_ChurchId_Month",
                table: "UncoveredCounts",
                columns: new[] { "ChurchId", "Month" },
                unique: true);

            // The constraints the model cannot express: see DatabaseConstraints. Keep this call if the migration is scaffolded again.
            DatabaseConstraints.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DatabaseConstraints.Down(migrationBuilder);

            migrationBuilder.DropTable(
                name: "Assignments");

            migrationBuilder.DropTable(
                name: "AuditEntries");

            migrationBuilder.DropTable(
                name: "Circumstances");

            migrationBuilder.DropTable(
                name: "ConnectionVisitees");

            migrationBuilder.DropTable(
                name: "CustomFieldValues");

            migrationBuilder.DropTable(
                name: "FieldPrivacyRoles");

            migrationBuilder.DropTable(
                name: "ImportColumnMappings");

            migrationBuilder.DropTable(
                name: "ImportFlags");

            migrationBuilder.DropTable(
                name: "LoginClaims");

            migrationBuilder.DropTable(
                name: "LoginExternalLogins");

            migrationBuilder.DropTable(
                name: "LoginTokens");

            migrationBuilder.DropTable(
                name: "MoodAnchors");

            migrationBuilder.DropTable(
                name: "Preferences");

            migrationBuilder.DropTable(
                name: "RolePermissions");

            migrationBuilder.DropTable(
                name: "RuleAcceptedKinds");

            migrationBuilder.DropTable(
                name: "RuleAcceptedReasons");

            migrationBuilder.DropTable(
                name: "RuleCoverageCounts");

            migrationBuilder.DropTable(
                name: "RuleCoveredCircumstanceTypes");

            migrationBuilder.DropTable(
                name: "RuleCoveredMembershipStatuses");

            migrationBuilder.DropTable(
                name: "StandingAssignments");

            migrationBuilder.DropTable(
                name: "UncoveredCounts");

            migrationBuilder.DropTable(
                name: "AuditActionLookup");

            migrationBuilder.DropTable(
                name: "Connections");

            migrationBuilder.DropTable(
                name: "FieldPrivacies");

            migrationBuilder.DropTable(
                name: "StandardImportFieldLookup");

            migrationBuilder.DropTable(
                name: "ImportFlagReasonLookup");

            migrationBuilder.DropTable(
                name: "ImportRuns");

            migrationBuilder.DropTable(
                name: "PreferenceKindLookup");

            migrationBuilder.DropTable(
                name: "PermissionLookup");

            migrationBuilder.DropTable(
                name: "CircumstanceTypes");

            migrationBuilder.DropTable(
                name: "Rules");

            migrationBuilder.DropTable(
                name: "TeamCaregivers");

            migrationBuilder.DropTable(
                name: "Kinds");

            migrationBuilder.DropTable(
                name: "Needs");

            migrationBuilder.DropTable(
                name: "OutcomeLookup");

            migrationBuilder.DropTable(
                name: "BuiltInFieldLookup");

            migrationBuilder.DropTable(
                name: "CustomFieldDefinitions");

            migrationBuilder.DropTable(
                name: "ContinuityLookup");

            migrationBuilder.DropTable(
                name: "UnitLookup");

            migrationBuilder.DropTable(
                name: "KindColorLookup");

            migrationBuilder.DropTable(
                name: "KindPictureLookup");

            migrationBuilder.DropTable(
                name: "Logins");

            migrationBuilder.DropTable(
                name: "Reasons");

            migrationBuilder.DropTable(
                name: "Teams");

            migrationBuilder.DropTable(
                name: "CustomFieldDataTypeLookup");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Persons");

            migrationBuilder.DropTable(
                name: "TeamTypeLookup");

            migrationBuilder.DropTable(
                name: "BuiltInRoleLookup");

            migrationBuilder.DropTable(
                name: "Households");

            migrationBuilder.DropTable(
                name: "MembershipStatuses");

            migrationBuilder.DropTable(
                name: "SourceSystems");

            migrationBuilder.DropTable(
                name: "Churches");
        }
    }
}

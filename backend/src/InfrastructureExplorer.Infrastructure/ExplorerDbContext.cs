using InfrastructureExplorer.Domain;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureExplorer.Infrastructure;

public sealed class ExplorerDbContext(DbContextOptions<ExplorerDbContext> options) : DbContext(options)
{
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<ObjectType> ObjectTypes => Set<ObjectType>();
    public DbSet<CatalogObject> CatalogObjects => Set<CatalogObject>();
    public DbSet<RelationshipType> RelationshipTypes => Set<RelationshipType>();
    public DbSet<CatalogRelationship> CatalogRelationships => Set<CatalogRelationship>();
    public DbSet<ObjectReuseGrant> ObjectReuseGrants => Set<ObjectReuseGrant>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Workspace>(entity =>
        {
            entity.ToTable("workspaces");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Key).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.DefaultClassification).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<ObjectType>(entity =>
        {
            entity.ToTable("object_types");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Key).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(32).IsRequired();
            entity.Property(x => x.AllowedParentTypeKeys).HasColumnType("text[]");
            entity.Property(x => x.AttributeSchemaJson).HasColumnType("jsonb");
            entity.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<CatalogObject>(entity =>
        {
            entity.ToTable("catalog_objects", t =>
            {
                t.HasCheckConstraint("ck_catalog_objects_no_self_parent", "\"ParentObjectId\" IS NULL OR \"ParentObjectId\" <> \"Id\"");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ObjectKey).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.OwnerTeam).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Environment).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Classification).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Lifecycle).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.SensitiveEndpoint).HasMaxLength(300);
            entity.Property(x => x.SensitiveNotes).HasMaxLength(2000);
            entity.Property(x => x.AttributesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.RowVersion).IsConcurrencyToken();

            entity.HasIndex(x => x.ObjectKey).IsUnique();
            entity.HasIndex(x => new { x.WorkspaceId, x.Lifecycle });
            entity.HasIndex(x => x.ParentObjectId);

            entity.HasOne(x => x.ObjectType)
                .WithMany()
                .HasForeignKey(x => x.ObjectTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Workspace)
                .WithMany(w => w.Objects)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ParentObject)
                .WithMany(p => p.Children)
                .HasForeignKey(x => x.ParentObjectId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RelationshipType>(entity =>
        {
            entity.ToTable("relationship_types");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Key).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.AllowedSourceTypeKeys).HasColumnType("text[]");
            entity.Property(x => x.AllowedTargetTypeKeys).HasColumnType("text[]");
            entity.Property(x => x.DefaultFlowCategory).HasMaxLength(32).IsRequired();
            entity.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<CatalogRelationship>(entity =>
        {
            entity.ToTable("catalog_relationships", t =>
            {
                t.HasCheckConstraint("ck_catalog_relationships_no_self_loop", "\"SourceObjectId\" <> \"TargetObjectId\"");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RelationshipKey).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Protocol).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ChannelOrPort).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Criticality).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Classification).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Lifecycle).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.SensitiveDetails).HasMaxLength(1000);
            entity.Property(x => x.RowVersion).IsConcurrencyToken();

            entity.HasIndex(x => x.RelationshipKey).IsUnique();
            entity.HasIndex(x => x.SourceObjectId);
            entity.HasIndex(x => x.TargetObjectId);
            entity.HasIndex(x => x.WorkspaceId);

            entity.HasOne(x => x.SourceObject)
                .WithMany(o => o.OutgoingRelationships)
                .HasForeignKey(x => x.SourceObjectId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TargetObject)
                .WithMany(o => o.IncomingRelationships)
                .HasForeignKey(x => x.TargetObjectId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.RelationshipType)
                .WithMany()
                .HasForeignKey(x => x.RelationshipTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Workspace)
                .WithMany(w => w.Relationships)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ObjectReuseGrant>(entity =>
        {
            entity.ToTable("object_reuse_grants");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.GrantedBy).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.ObjectId, x.TargetWorkspaceId }).IsUnique();

            entity.HasOne(x => x.Object)
                .WithMany(o => o.ReuseGrants)
                .HasForeignKey(x => x.ObjectId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TargetWorkspace)
                .WithMany()
                .HasForeignKey(x => x.TargetWorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.ToTable("audit_events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ActorId).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Action).HasMaxLength(64).IsRequired();
            entity.Property(x => x.TargetType).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Outcome).HasMaxLength(32).IsRequired();
            entity.Property(x => x.DetailsRedacted).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.AuthScheme).HasMaxLength(32).IsRequired();
            entity.HasIndex(x => x.OccurredAtUtc);
        });
    }
}

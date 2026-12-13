namespace Infrastructure.Common.Mappings;

internal static class MappingExtensions
{
    extension<TEntity>(EntityTypeBuilder<TEntity> builder) where TEntity : BaseEntity
    {
        public void ConfigureBaseEntity()
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .IsRequired()
                .ValueGeneratedNever();

            builder.Property(x => x.Active)
                .IsConcurrencyToken();

            builder.HasIndex(x => x.CreatedAt);
        }
    }
}

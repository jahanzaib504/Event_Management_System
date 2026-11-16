
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Data;

public partial class AppDbContext
{

    protected void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var isDeletedProperty = entityType.FindProperty("IsDeleted");

            if (isDeletedProperty != null &&
                isDeletedProperty.ClrType == typeof(bool))
            {
                var parameter = Expression.Parameter(
                    entityType.ClrType, "e");

                var property = Expression.Call(
                    typeof(EF),
                    nameof(EF.Property),
                    new[] { typeof(bool) },
                    parameter,
                    Expression.Constant("IsDeleted"));

                var condition = Expression.Equal(
                    property,
                    Expression.Constant(false));

                var lambda = Expression.Lambda(condition, parameter);

                modelBuilder.Entity(entityType.ClrType)
                    .HasQueryFilter(lambda);
            }
        }
    }
}
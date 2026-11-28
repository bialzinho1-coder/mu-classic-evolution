using Microsoft.EntityFrameworkCore;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Contexto de persistência do servidor (PostgreSQL, decisão #20). Esqueleto da Etapa 4 —
/// só Account/Character por ora, conforme Documentation/ROADMAP.md.
/// </summary>
public sealed class MuDbContext(DbContextOptions<MuDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Character> Characters => Set<Character>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasIndex(account => account.Username).IsUnique();
        });

        modelBuilder.Entity<Character>(entity =>
        {
            entity.HasIndex(character => character.Name).IsUnique();

            entity.HasOne(character => character.Account)
                .WithMany(account => account.Characters)
                .HasForeignKey(character => character.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

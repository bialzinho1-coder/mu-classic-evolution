using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<NetworkOptions>(builder.Configuration.GetSection(NetworkOptions.SectionName));

builder.Services.AddDbContextFactory<MuDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<ILoginService, LoginService>();
builder.Services.AddSingleton<ICharacterService, CharacterService>();
builder.Services.AddSingleton<IWorldService, WorldService>();
builder.Services.AddSingleton<MonsterSpawnRegistry>();
builder.Services.AddSingleton<ICombatService, CombatService>();
builder.Services.AddSingleton<IItemService, ItemService>();
builder.Services.AddSingleton<GuildService>();
builder.Services.AddSingleton<IGuildService>(sp => sp.GetRequiredService<GuildService>());
builder.Services.AddSingleton(sp => new GuildWarService(sp.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<MuDbContext>>(),
    sp.GetRequiredService<MonsterWorld>())); // decisão #98
builder.Services.AddHostedService<GuildWarTicker>();
builder.Services.AddSingleton(sp => new GuildWorldService(sp.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<MuDbContext>>(),
    sp.GetRequiredService<GuildService>(), sp.GetRequiredService<MonsterWorld>(), sp.GetRequiredService<GuildWarService>())); // decisão #97
builder.Services.AddSingleton<IGuildWorldService>(sp => sp.GetRequiredService<GuildWorldService>());
builder.Services.AddSingleton(sp => new SocialService(sp.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<MuDbContext>>(),
    sp.GetRequiredService<MonsterWorld>())); // decisão #99
builder.Services.AddSingleton<ISocialService>(sp => sp.GetRequiredService<SocialService>());
builder.Services.AddSingleton<BloodCastleService>(); // decisão #100
builder.Services.AddSingleton<IBloodCastleService>(sp => sp.GetRequiredService<BloodCastleService>());
builder.Services.AddHostedService<BloodCastleTicker>();
builder.Services.AddSingleton<DevilSquareService>(); // decisão #101
builder.Services.AddSingleton<IDevilSquareService>(sp => sp.GetRequiredService<DevilSquareService>());
builder.Services.AddHostedService<DevilSquareTicker>();
builder.Services.AddSingleton<ChaosCastleService>(); // decisão #102
builder.Services.AddSingleton<IChaosCastleService>(sp => sp.GetRequiredService<ChaosCastleService>());
builder.Services.AddHostedService<ChaosCastleTicker>();
builder.Services.AddSingleton<CastleSiegeService>(); // decisão #103
builder.Services.AddSingleton<ICastleSiegeService>(sp => sp.GetRequiredService<CastleSiegeService>());
builder.Services.AddHostedService<CastleSiegeTicker>();
builder.Services.AddSingleton<IEventService, EventService>();
builder.Services.AddSingleton<AttackCooldownRegistry>();
builder.Services.AddSingleton<RavenCooldownRegistry>(); // decisão #82
builder.Services.AddSingleton(_ => new ManaRegistry());
builder.Services.AddSingleton(_ => new PlayerHealthRegistry());
builder.Services.AddSingleton(sp => new MonsterAttackResolver(
    sp.GetRequiredService<PlayerHealthRegistry>(), sp.GetRequiredService<ManaRegistry>(), sp.GetRequiredService<AbilityGaugeRegistry>()));
builder.Services.AddSingleton(sp => new MonsterWorld(sp.GetRequiredService<MonsterAttackResolver>())
{
    Controls = sp.GetRequiredService<ActiveControlRegistry>(), // decisão #112: gelo dos monstros
});
// Decisão #112: taxa de XP (1× = o original).
CombatFormulas.ExperienceRate = builder.Configuration.GetValue("Game:ExperienceRate", 1.0);
builder.Services.AddSingleton<IMonsterService, MonsterService>();
builder.Services.AddSingleton<IShopService, ShopService>();
builder.Services.AddSingleton<VaultLockRegistry>(); // decisão #110
builder.Services.AddSingleton<InvasionService>(); // decisão #115: invasões
builder.Services.AddHostedService(sp => sp.GetRequiredService<InvasionService>());
builder.Services.AddSingleton<IVaultService, VaultService>();
builder.Services.AddSingleton(_ => new PartyRegistry());
builder.Services.AddSingleton<PartyExperience>();
builder.Services.AddSingleton<IPartyService, PartyService>();
builder.Services.AddSingleton<IChatService>(sp => new ChatService(
    sp.GetRequiredService<IDbContextFactory<MuDbContext>>(), sp.GetRequiredService<MonsterWorld>(), sp.GetRequiredService<PartyRegistry>(),
    invasions: sp.GetRequiredService<InvasionService>())); // decisão #115: "/invasao" (teste)
builder.Services.AddHostedService<MonsterWorldTicker>();
builder.Services.AddSingleton(_ => new SelfDefenseRegistry()); // decisão #94
builder.Services.AddSingleton<WorldPvpService>();
builder.Services.AddHostedService<PkTicker>();
builder.Services.AddSingleton(sp => new TradeService(sp.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<MuDbContext>>(),
    sp.GetRequiredService<MonsterWorld>(), sp.GetRequiredService<ILogger<TradeService>>())); // decisão #95
builder.Services.AddSingleton<ITradeService>(sp => sp.GetRequiredService<TradeService>());
builder.Services.AddSingleton<PersonalStoreService>(); // decisão #96
builder.Services.AddSingleton<IPersonalStoreService>(sp => sp.GetRequiredService<PersonalStoreService>());
builder.Services.AddSingleton<SkillCooldownRegistry>();
builder.Services.AddSingleton<AbilityGaugeRegistry>();
builder.Services.AddSingleton<ShieldRegistry>(); // decisão #105: SD
builder.Services.AddHostedService<VitalsRegenTicker>();
builder.Services.AddSingleton<ComboRegistry>(); // decisão #87
builder.Services.AddSingleton<ActiveBuffRegistry>();
builder.Services.AddSingleton<ActiveControlRegistry>();
builder.Services.AddSingleton<ISkillService, SkillService>();
builder.Services.AddSingleton(_ => new GroundItemRegistry());
builder.Services.AddHostedService<GameTcpListener>();

var environment = builder.Environment;
var host = builder.Build();

await DevelopmentSeed.ApplyMigrationsAndSeedAsync(host.Services, environment);

host.Run();

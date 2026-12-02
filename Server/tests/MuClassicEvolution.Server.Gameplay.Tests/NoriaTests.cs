using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #76 (Era 6e): Noria — NPCs, monstros em volta da vila e renascer na cidade do mapa.</summary>
public class NoriaTests
{
    [Fact]
    public void Noria_HasItsNpcs_AroundTheVillageCenter()
    {
        var noria = ShopCatalog.Npcs.Values.Where(n => n.MapId == 2).ToList();
        Assert.Contains(noria, n => n.Kind == NpcKind.ChaosMachine && n.Name == "Chaos Goblin");
        Assert.Contains(noria, n => n.Kind == NpcKind.Vault);
        Assert.Contains(noria, n => n.Name == "Elf Lala" && n.Stock.Contains(31) && n.Stock.Contains(ArmorSetRules.ItemId(CharacterClass.FairyElf, 0, EquipmentSlot.Armor)));
        Assert.Contains(noria, n => n.Name.StartsWith("Eo") && n.Stock.All(id => ArcheryRules.IsBow(id) || id == ArcheryRules.Arrows)); // arcos e flechas (decisão #78)
        Assert.All(noria, n => Assert.True(Math.Abs(n.X - 500) <= 120 && Math.Abs(n.Y - 500) <= 120, $"{n.Name} longe do centro"));
    }

    [Fact]
    public void Noria_MonstersLiveOutsideTheVillage_AndTheWorldRunsThem()
    {
        var spawns = MonsterCatalog.SpawnsByMap[2].Where(s => !s.Guard && !InvasionRules.IsInvasionSpawn(s.SpawnId)).ToList(); // #108: os guardas ficam na saída da vila
        Assert.Equal(new[] { "Agon", "Beetle Monster", "Chain Scorpion", "Elite Goblin", "Forest Monster", "Goblin", "Hunter", "Stone Golem" }, spawns.Select(s => s.Name).Distinct().OrderBy(n => n));
        Assert.All(spawns, s => Assert.True(Math.Sqrt(Math.Pow(s.HomeX - 500, 2) + Math.Pow(s.HomeY - 500, 2)) > 220, $"{s.Name} dentro da vila"));
        Assert.Equal(spawns.Count, spawns.Select(s => s.SpawnId).Distinct().Count());

        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()));
        Assert.True(world.Manages(2));
        Assert.Equal(18 + 4 + 35, world.Monsters(2).Count); // #112; #115: invasões (adormecidas)
    }

    [Fact]
    public void Respawn_IsTheTownOfTheMap()
    {
        Assert.Equal((2, 500, 585), MapCatalog.RespawnPoint(2));
        Assert.Equal((1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y), MapCatalog.RespawnPoint(1)); // #118
        Assert.Equal((3, 500, 585), MapCatalog.RespawnPoint(3)); // Devias (decisão #77)
        Assert.Equal((1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y), MapCatalog.RespawnPoint(4)); // Dungeon ainda não tem cidade
        Assert.True(MapCatalog.HasScenery(2));
        Assert.False(MapCatalog.HasScenery(4));
    }
}

using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Alcance dos golpes do personagem em monstro, em unidades lógicas (decisão #65) — 35 = 4,2 m, com folga pro atraso da posição.</summary>
public static class PlayerReach
{
    public const float Melee = 35f;
    public const float Skill = 70f;
    public const float AreaRadius = 60f;
}

/// <summary>
/// Monstros vivos dos mapas normais (decisão #65, Era 4a): posição, HP, alvo e respawn de cada
/// spawn com casa (<see cref="MonsterTemplate.HasHome"/>), movidos por <see cref="MonsterBrain"/>
/// a cada <see cref="Tick"/>. Também sabe onde estão os personagens conectados (presença,
/// atualizada por entrar no mundo, andar e consultar os monstros) e guarda, por personagem, os
/// golpes que ele levou desde a última consulta — o cliente recebe tudo na consulta seguinte.
/// Desde a decisão #72 (Era 6a) a mesma consulta devolve os outros jogadores por perto.
/// Tudo em memória; morte é devolvida por <see cref="Tick"/> pra quem chama gravar a posição.
/// </summary>
/// <summary>Monstro morto por uma invocação (decisão #86): a dona ganha XP, Zen e o drop.</summary>
public readonly record struct SummonKill(Guid Owner, int MapId, int MonsterLevel, string MonsterName, float X, float Y, string SummonName);

public sealed class MonsterWorld
{
    /// <summary>Personagem some do mundo dos monstros se ficar esse tempo sem andar nem consultar.</summary>
    public static readonly TimeSpan PresenceTimeout = TimeSpan.FromSeconds(6);

    /// <summary>Depois de morrer, nenhum monstro mira o personagem por esse tempo (ele está caído/renascendo).</summary>
    public static readonly TimeSpan DeathGrace = TimeSpan.FromSeconds(3);

    private sealed class Presence
    {
        public required Guid CharacterId { get; init; }
        public string Name { get; set; } = "";
        public byte ClassId { get; set; }
        public int QuestState { get; set; } // decisão #108
        public double PoisonFor { get; set; } // decisão #113: envenenado no PvP
        public double PoisonTickIn { get; set; }
        public HashSet<string> Blocked { get; set; } = new(StringComparer.OrdinalIgnoreCase); // decisão #111
        public int MapId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public DateTimeOffset LastSeen { get; set; }
        public DefenderStats Stats { get; set; }
        public DateTimeOffset StatsAt { get; set; }
        public DateTimeOffset DiedAt { get; set; } = DateTimeOffset.MinValue;
        public DateTimeOffset RelocatedAt { get; set; } = DateTimeOffset.MinValue;
        public List<MonsterHitInfo> PendingHits { get; } = new();
        public List<ChatLine> PendingChat { get; } = new();
        public (int MapId, int X, int Y)? PendingDeath { get; set; }
        public (int MapId, int X, int Y)? PendingTeleport { get; set; }
        public int MountWear { get; set; }
        public int ArmorWear { get; set; } // decisão #89: golpes que gastaram uma peça de defesa
        public int PkLevel { get; set; } // decisão #94
        public string StoreName { get; set; } = ""; // decisão #96
        public string GuildName { get; set; } = ""; // decisão #97
        public string GuildEmblem { get; set; } = "";
        public (int MapId, float X, float Y)? DeathSpot { get; set; } // decisão #94: onde caiu (o PK pode deixar item lá)
    }

    /// <summary>Decisão #82: o Dark Lord convocou — leva o personagem e avisa o cliente na próxima consulta.</summary>
    /// <summary>Decisão #103: quem pode bater nesse monstro (nulo = todos). Os portões e estátuas do cerco só apanham dos atacantes.</summary>
    public Func<int, int, Guid, bool>? HitAllowed { get; set; }

    /// <summary>Decisão #103: onde o personagem renasce quando cai nesse mapa (nulo = a cidade do mapa). No cerco, cada lado tem o seu.</summary>
    public Func<Guid, int, (int MapId, int X, int Y)?>? RespawnOverride { get; set; }

    private (int MapId, int X, int Y) RespawnFor(Guid characterId, int mapId) => RespawnOverride?.Invoke(characterId, mapId) ?? MapCatalog.RespawnPoint(mapId);

    public void Teleport(Guid characterId, int mapId, int x, int y)
    {
        Relocate(characterId, mapId, x, y);
        lock (_lock)
            if (_players.TryGetValue(characterId, out var p)) p.PendingTeleport = (mapId, x, y);
    }

    /// <summary>Quantos pontos de durabilidade as peças de defesa perderam desde a última consulta (decisão #89).</summary>
    public int TakeArmorWear(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p)) return 0;
            var wear = p.ArmorWear;
            p.ArmorWear = 0;
            return wear;
        }
    }

    /// <summary>Desgaste do cavalo desde a última consulta (quem chama grava no banco).</summary>
    public int TakeMountWear(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p)) return 0;
            var wear = p.MountWear;
            p.MountWear = 0;
            return wear;
        }
    }

    private readonly Dictionary<int, Dictionary<int, MonsterState>> _maps = new();

    // Decisão #86: invocações da elfa (uma por dona) e as mortes que elas causaram (quem chama dá XP/Zen/drop à dona).
    private readonly Dictionary<Guid, (SummonState State, int MapId)> _summons = new();
    private readonly List<SummonKill> _summonKills = new();
    private readonly Dictionary<Guid, Presence> _players = new();
    private readonly MonsterAttackResolver _resolver;
    private readonly Func<DateTimeOffset> _clock;
    private readonly Random _random;
    private readonly Lock _lock = new();

    /// <summary>Decisão #113: marca do abate pelo veneno (vai no lugar do nome da invocação).</summary>
    public const string PoisonKill = "☠";

    /// <summary>Decisão #112: pra o gelo dos monstros deixar o jogador lento (posto pelo Program).</summary>
    public ActiveControlRegistry? Controls { get; set; }

    public MonsterWorld(MonsterAttackResolver resolver, Func<DateTimeOffset>? clock = null, Random? random = null)
    {
        (_resolver, _clock, _random) = (resolver, clock ?? (() => DateTimeOffset.UtcNow), random ?? new Random());
        foreach (var (mapId, spawns) in MonsterCatalog.SpawnsByMap)
        {
            var living = spawns.Where(s => s.HasHome).ToDictionary(s => s.SpawnId, MonsterState.FromTemplate);
            if (living.Count > 0) _maps[mapId] = living;
        }
    }

    public bool Manages(int mapId) => _maps.ContainsKey(mapId);

    // --- personagens ---------------------------------------------------------------------------

    public void UpdatePresence(Guid characterId, int mapId, int x, int y)
    {
        lock (_lock)
        {
            var p = GetOrAddPresence(characterId);
            (p.MapId, p.X, p.Y, p.LastSeen) = (mapId, x, y, _clock());
        }
    }

    /// <summary>Nome e classe pra quem vê o personagem (decisão #72).</summary>
    public void UpdateIdentity(Guid characterId, string name, byte classId, int questState = 0)
    {
        lock (_lock)
        {
            var p = GetOrAddPresence(characterId);
            (p.Name, p.ClassId, p.QuestState) = (name, classId, questState); // #108: a 2ª classe aparece pros outros
        }
    }

    /// <summary>Decisão #108: classe de quem está no mundo (bônus de party por classes diferentes).</summary>
    public byte ClassOf(Guid characterId)
    {
        lock (_lock) return _players.TryGetValue(characterId, out var p) ? p.ClassId : (byte)0;
    }

    /// <summary>Decisão #94: degrau de PK de quem está conectado (os outros veem a cor do nome).</summary>
    public void UpdatePk(Guid characterId, int pkLevel)
    {
        lock (_lock)
            if (_players.TryGetValue(characterId, out var p)) p.PkLevel = pkLevel;
    }

    /// <summary>Decisão #97: guilda e emblema de quem está conectado (vazio = sem guilda).</summary>
    public void UpdateGuild(Guid characterId, string guildName, string emblem)
    {
        lock (_lock)
            if (_players.TryGetValue(characterId, out var p)) (p.GuildName, p.GuildEmblem) = (guildName, emblem);
    }

    /// <summary>Decisão #96: loja pessoal aberta (nome) ou fechada (vazio).</summary>
    public void UpdateStore(Guid characterId, string storeName)
    {
        lock (_lock)
            if (_players.TryGetValue(characterId, out var p)) p.StoreName = storeName;
    }

    /// <summary>Decisão #94: caiu em PvP — renasce na cidade do mapa, como quando um monstro mata.</summary>
    public (int MapId, int X, int Y) KillPlayer(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p)) return MapCatalog.RespawnPoint(1);
            var respawn = RespawnFor(characterId, p.MapId);
            p.DeathSpot = (p.MapId, p.X, p.Y);
            (p.MapId, p.X, p.Y, p.DiedAt, p.PendingDeath) = (respawn.MapId, respawn.X, respawn.Y, _clock(), respawn);
            _summons.Remove(characterId);
            foreach (var map in _maps.Values)
            foreach (var m in map.Values.Where(m => m.Target == characterId))
            {
                m.Target = null;
                m.Returning = true;
            }
            return respawn;
        }
    }

    /// <summary>Onde o personagem caiu da última vez (e esquece).</summary>
    public (int MapId, float X, float Y)? TakeDeathSpot(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p)) return null;
            var spot = p.DeathSpot;
            p.DeathSpot = null;
            return spot;
        }
    }

    /// <summary>Até onde se vê outro jogador (unidades lógicas — 300 = 36 m, mais que a tela).</summary>
    public const float PlayerViewRange = 300f;

    /// <summary>Decisão #118: até onde o cliente recebe os monstros (≈ 54 m — bem além do que a câmera mostra).</summary>
    public const float MonsterViewRange = 450f;

    /// <summary>Outros jogadores no mesmo mapa e perto de quem consulta (decisão #72).</summary>
    public List<PlayerView> PlayersNear(Guid viewerId)
    {
        lock (_lock) return PlayersNearLocked(viewerId);
    }

    private List<PlayerView> PlayersNearLocked(Guid viewerId)
    {
        if (!_players.TryGetValue(viewerId, out var viewer)) return [];
        var now = _clock();
        return _players.Values
            .Where(p => p.CharacterId != viewerId && p.MapId == viewer.MapId && p.Name != ""
                        && (p.X - viewer.X) * (p.X - viewer.X) + (p.Y - viewer.Y) * (p.Y - viewer.Y) <= PlayerViewRange * PlayerViewRange)
            .Select(p => new PlayerView(p.CharacterId, p.Name, p.ClassId, p.Stats.Level, p.X, p.Y, now - p.DiedAt < DeathGrace, (byte)p.PkLevel, p.StoreName, p.GuildName, p.GuildEmblem, p.QuestState))
            .ToList();
    }

    /// <summary>Personagem conectado com esse nome (sem diferenciar maiúsculas), ou nulo — pro sussurro (decisão #73).</summary>
    public (Guid CharacterId, string Name)? FindOnline(string name)
    {
        lock (_lock)
            return _players.Values.FirstOrDefault(p => p.Name != "" && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } p
                ? (p.CharacterId, p.Name)
                : null;
    }

    public bool IsOnline(Guid characterId)
    {
        lock (_lock) return _players.TryGetValue(characterId, out var p) && p.Name != "";
    }

    /// <summary>Nome, nível e onde está um personagem conectado (party, decisão #74), ou nulo.</summary>
    public (string Name, int Level, int MapId, float X, float Y, bool Dead)? Info(Guid characterId)
    {
        lock (_lock)
            return _players.TryGetValue(characterId, out var p) && p.Name != ""
                ? (p.Name, p.Stats.Level, p.MapId, p.X, p.Y, _clock() - p.DiedAt < DeathGrace)
                : null;
    }

    /// <summary>Membros que dividem a XP de uma morte (decisão #74): conectados, vivos, no mapa de quem matou e a até <see cref="PlayerViewRange"/>.</summary>
    public List<(Guid Id, int Level)> PartyEligible(Guid killerId, IEnumerable<Guid> members)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(killerId, out var killer)) return [(killerId, 1)];
            var now = _clock();
            var list = new List<(Guid, int)>();
            foreach (var id in members.Distinct())
            {
                if (!_players.TryGetValue(id, out var p) || p.MapId != killer.MapId || now - p.DiedAt < DeathGrace) continue;
                if (id != killerId && (p.X - killer.X) * (p.X - killer.X) + (p.Y - killer.Y) * (p.Y - killer.Y) > PlayerViewRange * PlayerViewRange) continue;
                list.Add((id, Math.Max(1, p.Stats.Level)));
            }
            if (!list.Exists(e => e.Item1 == killerId)) list.Add((killerId, Math.Max(1, killer.Stats.Level)));
            return list;
        }
    }

    /// <summary>Quem está conectado agora (pro chat de guilda).</summary>
    public HashSet<Guid> OnlineIds()
    {
        lock (_lock) return _players.Keys.ToHashSet();
    }

    /// <summary>Guarda a linha pra cada destinatário conectado; chega na próxima consulta dele (decisão #73).</summary>
    public void EnqueueChat(IEnumerable<Guid> recipients, ChatLine line)
    {
        lock (_lock)
            foreach (var id in recipients.Distinct())
                if (_players.TryGetValue(id, out var p) && p.PendingChat.Count < MaxPendingChat)
                    p.PendingChat.Add(line);
    }

    /// <summary>Decisão #111: anúncio pra todos os conectados (dourado, no alto da tela).</summary>
    public void Announce(string text) => EnqueueChat(OnlineIds(), new ChatLine((byte)ChatKind.Announcement, Guid.Empty, "", "", text));

    /// <summary>Decisão #111: a lista de bloqueados de quem entrou (vem do banco).</summary>
    public void SetBlocked(Guid characterId, IEnumerable<string> names)
    {
        lock (_lock) GetOrAddPresence(characterId).Blocked = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Decisão #111: <paramref name="recipientId"/> bloqueou <paramref name="senderName"/>?</summary>
    public bool Blocks(Guid recipientId, string senderName)
    {
        lock (_lock) return _players.TryGetValue(recipientId, out var p) && p.Blocked.Contains(senderName);
    }

    /// <summary>Limite de linhas guardadas por personagem entre duas consultas (proteção contra acúmulo).</summary>
    public const int MaxPendingChat = 50;

    public void UpdateStats(Guid characterId, DefenderStats stats)
    {
        lock (_lock)
        {
            var p = GetOrAddPresence(characterId);
            (p.Stats, p.StatsAt) = (stats, _clock());
        }
    }

    /// <summary>A ficha de combate guardada está velha (ou não existe)? Quem consulta relê do banco.</summary>
    public bool NeedsStats(Guid characterId, TimeSpan maxAge)
    {
        lock (_lock)
            return !_players.TryGetValue(characterId, out var p) || p.Stats.Level == 0 || _clock() - p.StatsAt > maxAge || _clock() - p.LastSeen > PresenceTimeout;
    }

    public int MaxHpOf(Guid characterId)
    {
        lock (_lock) return _players.TryGetValue(characterId, out var p) && p.Stats.Level > 0 ? p.Stats.MaxHp : 0;
    }

    /// <summary>Morreu há pouco? Devolve pra onde foi levado (o servidor recusa movimento antigo nesse intervalo).</summary>
    public (int MapId, int X, int Y)? RecentDeath(Guid characterId)
    {
        lock (_lock)
            return _players.TryGetValue(characterId, out var p) && _clock() - p.DiedAt < DeathGrace ? (p.MapId, (int)p.X, (int)p.Y) : null;
    }

    /// <summary>Morreu ou usou o Pergaminho de Retorno há pouco? (decisão #68) Movimento antigo é recusado nesse intervalo.</summary>
    public (int MapId, int X, int Y)? RecentRelocation(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p)) return null;
            var now = _clock();
            return now - p.DiedAt < DeathGrace || now - p.RelocatedAt < DeathGrace ? (p.MapId, (int)p.X, (int)p.Y) : null;
        }
    }

    /// <summary>
    /// Logo depois de morrer ou usar o Pergaminho de Retorno, um movimento pedido longe do lugar
    /// novo é "velho" (o cliente ainda não sabia da mudança) e é recusado. Um movimento perto do
    /// lugar novo é o herói andando de lá — esse vale (decisão #68; antes até ele era recusado).
    /// </summary>
    public static bool IsStaleMove(int relocatedX, int relocatedY, int targetX, int targetY, double maxStep)
    {
        var dx = targetX - relocatedX;
        var dy = targetY - relocatedY;
        return dx * dx + dy * dy > maxStep * maxStep;
    }

    /// <summary>Teleporte (Pergaminho de Retorno): monstros largam o alvo e a posição muda na hora.</summary>
    public void Relocate(Guid characterId, int mapId, int x, int y)
    {
        lock (_lock)
        {
            var p = GetOrAddPresence(characterId);
            (p.MapId, p.X, p.Y, p.RelocatedAt, p.LastSeen) = (mapId, x, y, _clock(), _clock());
            foreach (var monsters in _maps.Values)
            foreach (var m in monsters.Values.Where(m => m.Target == characterId))
            {
                m.Target = null;
                m.Returning = true;
            }
        }
    }

    // --- golpes do jogador ---------------------------------------------------------------------

    public MonsterView? Get(int mapId, int spawnId)
    {
        lock (_lock)
            return _maps.TryGetValue(mapId, out var monsters) && monsters.TryGetValue(spawnId, out var m) ? View(m, Guid.Empty) : null;
    }

    /// <summary>Decisão #100: monstro morto (mapa, spawn, quem matou — o dono, se foi invocação/reflexo). Os eventos contam por aqui.</summary>
    public event Action<int, int, Guid>? MonsterKilled;

    /// <summary>Decisão #100: acorda os monstros que passam no filtro (os já acordados continuam como estão) e adormece o resto.</summary>
    public void SetAwake(int mapId, Func<MonsterState, bool> awake)
    {
        lock (_lock)
        {
            if (!_maps.TryGetValue(mapId, out var monsters)) return;
            foreach (var m in monsters.Values)
            {
                var wanted = awake(m);
                if (wanted && m.Dormant) m.SetDormant(false);
                else if (!wanted && !m.Dormant) m.SetDormant(true);
            }
        }
    }

    /// <summary>Decisão #102: monstros fora da área (Chaos Castle encolhendo) são puxados pra borda de dentro.</summary>
    public void ClampMonsters(int mapId, (int X0, int Y0, int X1, int Y1) area)
    {
        lock (_lock)
            if (_maps.TryGetValue(mapId, out var monsters))
                foreach (var m in monsters.Values.Where(m => m.Alive))
                {
                    (m.X, m.Y) = (Math.Clamp(m.X, area.X0 + 5, area.X1 - 5), Math.Clamp(m.Y, area.Y0 + 5, area.Y1 - 5));
                    // A casa também vem pra dentro (senão o monstro volta andando pra fora da borda).
                    (m.HomeX, m.HomeY) = (Math.Clamp(m.HomeX, area.X0 + 5, area.X1 - 5), Math.Clamp(m.HomeY, area.Y0 + 5, area.Y1 - 5));
                    (m.WanderX, m.WanderY) = (m.X, m.Y);
                }
    }

    /// <summary>Decisão #100: os monstros do filtro param de renascer (os vivos continuam até morrer).</summary>
    public void StopRespawning(int mapId, Func<MonsterState, bool> which)
    {
        lock (_lock)
            if (_maps.TryGetValue(mapId, out var monsters))
                foreach (var m in monsters.Values.Where(which)) m.StopRespawning = true;
    }

    /// <summary>Aplica o golpe de um personagem; devolve HP restante e se morreu (o monstro passa a perseguir quem bateu).</summary>
    public (int Hp, int MaxHp, bool Killed)? Hit(int mapId, int spawnId, int damage, Guid attacker)
    {
        lock (_lock)
        {
            if (!_maps.TryGetValue(mapId, out var monsters) || !monsters.TryGetValue(spawnId, out var m) || !m.Alive) return null;
            if (m.Guard) return null; // decisão #108: guardas são invencíveis
            if (HitAllowed is { } allowed && !allowed(mapId, spawnId, attacker)) return null; // decisão #103
            var killed = MonsterBrain.ApplyDamage(m, damage, attacker);
            if (killed) MonsterKilled?.Invoke(mapId, spawnId, attacker);
            return (m.Hp, m.MaxHp, killed);
        }
    }

    /// <summary>Decisão #84: Gelo (lento) ou Flecha de Gelo (congelado) num monstro vivo.</summary>
    /// <summary>
    /// Decisão #113: o Veneno do mago — chance 1/(resistência ao veneno + 1) do monstro, como no original; envenenado, perde 3% do HP
    /// atual a cada 3 s por 20 s (e quem envenenou fica com a XP se ele morrer disso). Devolve se pegou.
    /// </summary>
    public bool Poison(int mapId, int spawnId, Guid attacker)
    {
        lock (_lock)
        {
            if (!_maps.TryGetValue(mapId, out var monsters) || !monsters.TryGetValue(spawnId, out var m) || !m.Alive || m.PoisonFor > 0) return false;
            if (!ClassicSkills.ResistRoll(m.Sheet.PoisonResist, _random.NextDouble())) return false;
            (m.PoisonFor, m.PoisonTickIn, m.PoisonedBy) = (ClassicSkills.PoisonSeconds, ClassicSkills.PoisonTickSeconds, attacker);
            return true;
        }
    }

    /// <summary>Decisão #113: jogador envenenado no PvP (perde 3% do HP atual a cada 3 s, mas o veneno não derruba — fica com 1).</summary>
    public bool PoisonPlayer(Guid targetId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(targetId, out var p) || p.PoisonFor > 0) return false;
            if (!ClassicSkills.ResistRoll(p.Stats.PoisonResist, _random.NextDouble())) return false; // #114: Anel de Veneno
            (p.PoisonFor, p.PoisonTickIn) = (ClassicSkills.PoisonSeconds, ClassicSkills.PoisonTickSeconds);
            return true;
        }
    }

    /// <summary>Decisão #114: o jogador resistiu ao gelo (Anel de Gelo)?</summary>
    public bool PlayerResistsIce(Guid characterId)
    {
        lock (_lock)
            return _players.TryGetValue(characterId, out var p) && !ClassicSkills.ResistRoll(p.Stats.IceResist, _random.NextDouble());
    }

    /// <summary>Decisão #114: o Antídoto tira o veneno. Devolve se estava envenenado.</summary>
    public bool CurePoison(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p) || p.PoisonFor <= 0) return false;
            p.PoisonFor = 0;
            return true;
        }
    }

    /// <summary>Decisão #113: a resistência ao gelo do monstro (chance 1/(resistência + 1) de pegar).</summary>
    public bool ResistsIce(int mapId, int spawnId)
    {
        lock (_lock)
            return _maps.TryGetValue(mapId, out var monsters) && monsters.TryGetValue(spawnId, out var m)
                   && !ClassicSkills.ResistRoll(m.Sheet.IceResist, _random.NextDouble());
    }

    public void Chill(int mapId, int spawnId, double seconds, bool freeze)
    {
        lock (_lock)
            if (_maps.TryGetValue(mapId, out var monsters) && monsters.TryGetValue(spawnId, out var m))
                MonsterBrain.Chill(m, seconds, freeze);
    }

    public IReadOnlyList<MonsterView> Monsters(int mapId)
    {
        lock (_lock)
            return _maps.TryGetValue(mapId, out var monsters) ? monsters.Values.Select(m => View(m, Guid.Empty)).ToList() : [];
    }

    // --- relógio -------------------------------------------------------------------------------

    /// <summary>Avança o mundo <paramref name="dt"/> segundos. Devolve quem morreu (pra gravar a nova posição).</summary>
    public List<(Guid CharacterId, int MapId, int X, int Y)> Tick(double dt)
    {
        var deaths = new List<(Guid, int, int, int)>();
        lock (_lock)
        {
            var now = _clock();
            foreach (var stale in _players.Values.Where(p => now - p.LastSeen > PresenceTimeout).Select(p => p.CharacterId).ToList())
                _players.Remove(stale);

            foreach (var (mapId, monsters) in _maps)
            {
                var targets = _players.Values
                    .Where(p => p.MapId == mapId && p.Stats.Level > 0)
                    .Select(p => new BrainTarget(p.CharacterId, p.X, p.Y, now - p.DiedAt >= DeathGrace,
                        PkRules.IsOutlaw(p.PkLevel) && !PkRules.IsSafe(mapId, p.X, p.Y))) // decisão #108: guardas
                    .Concat(_summons.Values.Where(s => s.MapId == mapId).Select(s => new BrainTarget(s.State.Id, s.State.X, s.State.Y))) // decisão #86
                    .ToList();
                var attacks = new List<MonsterAttackIntent>();
                // Decisão #113: o veneno tira 3% do HP atual a cada 3 s; se matar, quem envenenou fica com a XP.
                foreach (var m in monsters.Values.Where(m => m.Alive && m.PoisonFor > 0))
                {
                    m.PoisonFor -= dt;
                    m.PoisonTickIn -= dt;
                    if (m.PoisonTickIn > 0) continue;
                    m.PoisonTickIn = ClassicSkills.PoisonTickSeconds;
                    if (MonsterBrain.ApplyDamage(m, Math.Max(1, (int)(m.Hp * ClassicSkills.PoisonFraction)), m.PoisonedBy))
                    {
                        _summonKills.Add(new SummonKill(m.PoisonedBy, mapId, m.Level, m.Name, m.X, m.Y, PoisonKill));
                        MonsterKilled?.Invoke(mapId, m.SpawnId, m.PoisonedBy);
                    }
                }
                var blocked = MapObstacles.For(mapId); // decisão #109: os monstros não atravessam paredes
                foreach (var m in monsters.Values) MonsterBrain.Step(m, dt, targets, _random, attacks, blocked);
                MonsterBrain.Separate(monsters.Values.ToList(), dt, blocked);

                foreach (var attack in attacks)
                {
                    if (HitSummonLocked(attack.TargetId, attack, monsters)) continue; // decisão #86: bateu na invocação
                    if (!_players.TryGetValue(attack.TargetId, out var p) || now - p.DiedAt < DeathGrace) continue;
                    var hit = _resolver.Resolve(p.CharacterId, p.Stats, attack.Sheet); // decisão #112
                    // Decisão #112: o Ice Monster deixa lento (como o Gelo do mago), com o teto anti-trava do PvP.
                    if (!hit.Missed && !hit.Died && attack.Sheet.Attack == MonsterAttackKind.Ice && ClassicSkills.ResistRoll(p.Stats.IceResist, _random.NextDouble()) // #114: Anel de Gelo
                        && Controls?.TryApplyControl(p.CharacterId, ControlType.Slow, 0.5) == true
                        && p.PendingChat.Count < MaxPendingChat)
                        p.PendingChat.Add(new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", "O frio do Ice Monster te deixou lento!"));
                    p.PendingHits.Add(new MonsterHitInfo(attack.SpawnId, hit.Damage, hit.Missed));
                    if (hit.MountWorn) p.MountWear++;
                    if (hit.ArmorWorn) p.ArmorWear++;
                    // Decisão #91: o dano refletido volta pro monstro; se ele morrer, conta como morte do personagem.
                    if (hit.Reflected > 0 && monsters.TryGetValue(attack.SpawnId, out var reflector) && reflector.Alive
                        && MonsterBrain.ApplyDamage(reflector, hit.Reflected, p.CharacterId))
                    {
                        _summonKills.Add(new SummonKill(p.CharacterId, mapId, reflector.Level, reflector.Name, reflector.X, reflector.Y, ""));
                        MonsterKilled?.Invoke(mapId, reflector.SpawnId, p.CharacterId);
                    }
                    if (!hit.Died) continue;

                    var (rMap, rx, ry) = RespawnFor(p.CharacterId, mapId);
                    p.DeathSpot = (p.MapId, p.X, p.Y); // decisão #94
                    (p.MapId, p.X, p.Y, p.DiedAt, p.PendingDeath) = (rMap, rx, ry, now, (rMap, rx, ry));
                    deaths.Add((p.CharacterId, rMap, rx, ry));
                    _summons.Remove(p.CharacterId); // decisão #86: a invocação some quando a dona cai
                    foreach (var other in monsters.Values.Where(o => o.Target == p.CharacterId))
                    {
                        other.Target = null;
                        other.Returning = true;
                    }
                }
            }
            StepSummonsLocked(dt, now); // decisão #86
            // Decisão #113: jogadores envenenados (PvP) — 3% do HP atual a cada 3 s, sem derrubar.
            foreach (var p in _players.Values.Where(p => p.PoisonFor > 0))
            {
                p.PoisonFor -= dt;
                p.PoisonTickIn -= dt;
                if (p.PoisonTickIn > 0 || p.Stats.Level == 0) continue;
                p.PoisonTickIn = ClassicSkills.PoisonTickSeconds;
                var maxHp = p.Stats.MaxHp;
                var hp = _resolver.Health.GetCurrentHp(p.CharacterId, maxHp);
                var damage = Math.Min(hp - 1, Math.Max(1, (int)(hp * ClassicSkills.PoisonFraction)));
                if (damage > 0) _resolver.Health.ApplyDamage(p.CharacterId, maxHp, damage);
            }
        }
        return deaths;
    }

    /// <summary>Monstros do mapa do personagem + golpes que ele levou desde a última consulta (e se morreu).</summary>
    public MonstersSnapshot Poll(Guid characterId)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(characterId, out var p)) return new MonstersSnapshot([], [], null);
            p.LastSeen = _clock();
            // Decisão #118: só os monstros por perto (Lorencia tem 290) — os outros o cliente esconde até chegar perto.
            var monsters = _maps.TryGetValue(p.MapId, out var map)
                ? map.Values.Where(m => !m.Dormant && (m.X - p.X) * (m.X - p.X) + (m.Y - p.Y) * (m.Y - p.Y) <= MonsterViewRange * MonsterViewRange)
                    .Select(m => View(m, characterId)).ToList()
                : []; // #100
            var hits = p.PendingHits.ToList();
            var death = p.PendingDeath;
            var chat = p.PendingChat.ToList();
            var teleport = p.PendingTeleport;
            p.PendingHits.Clear();
            p.PendingDeath = null;
            p.PendingTeleport = null;
            p.PendingChat.Clear();
            return new MonstersSnapshot(monsters, hits, death is { } d ? new RespawnInfo(d.MapId, d.X, d.Y) : null, PlayersNearLocked(characterId), chat,
                Teleport: teleport is { } t ? new RespawnInfo(t.MapId, t.X, t.Y) : null, Summons: SummonsNearLocked(characterId));
        }
    }

    // --- invocações da elfa (decisão #86) ------------------------------------------------------

    /// <summary>Chama a invocação do lado da dona (troca a que já existia). Devolve o motivo de não dar, ou nulo.</summary>
    public string? Summon(Guid ownerId, SummonKind kind)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(ownerId, out var p) || !_maps.ContainsKey(p.MapId)) return "Não dá pra invocar aqui.";
            _summons[ownerId] = (SummonRules.Create(ownerId, kind, p.X + 12, p.Y + 6), p.MapId);
            return null;
        }
    }

    public void Dismiss(Guid ownerId)
    {
        lock (_lock) _summons.Remove(ownerId);
    }

    /// <summary>A invocação da dona (cópia do estado), ou nulo.</summary>
    public (SummonState State, int MapId)? SummonOf(Guid ownerId)
    {
        lock (_lock) return _summons.TryGetValue(ownerId, out var s) ? s : null;
    }

    private readonly List<(Guid Owner, Guid Target, int Level, string Name)> _summonPvpHits = new();

    /// <summary>Decisão #106: a invocação passa a atacar o jogador que a dona atacou (no PvP).</summary>
    public void SetSummonPlayerTarget(Guid owner, Guid target)
    {
        lock (_lock)
            if (_summons.TryGetValue(owner, out var s)) s.State.PlayerTarget = target;
    }

    /// <summary>Golpes das invocações em jogadores desde a última chamada (o PvP resolve o dano).</summary>
    public List<(Guid Owner, Guid Target, int Level, string Name)> TakeSummonPvpHits()
    {
        lock (_lock)
        {
            var hits = _summonPvpHits.ToList();
            _summonPvpHits.Clear();
            return hits;
        }
    }

    /// <summary>Monstros que as invocações mataram desde a última chamada.</summary>
    public List<SummonKill> TakeSummonKills()
    {
        lock (_lock)
        {
            var kills = _summonKills.ToList();
            _summonKills.Clear();
            return kills;
        }
    }

    private void StepSummonsLocked(double dt, DateTimeOffset now)
    {
        foreach (var (owner, (summon, mapId)) in _summons.ToList())
        {
            if (!_players.TryGetValue(owner, out var p) || now - p.DiedAt < DeathGrace)
            {
                _summons.Remove(owner); // a dona saiu ou caiu: a invocação some, como no original
                continue;
            }
            if (p.MapId != mapId)
            {
                (summon.X, summon.Y, summon.Target) = (p.X + 12, p.Y + 6, null);
                _summons[owner] = (summon, p.MapId);
                continue;
            }
            // Decisão #106: atrás do jogador que a dona atacou, enquanto ele estiver vivo e perto.
            if (summon.PlayerTarget is { } pvp)
            {
                if (_players.TryGetValue(pvp, out var tp) && tp.MapId == mapId && now - tp.DiedAt >= DeathGrace
                    && MonsterBrain.Distance(tp.X, tp.Y, p.X, p.Y) <= SummonRules.GuardRadius * 2)
                {
                    if (SummonRules.StepAgainstPlayer(summon, tp.X, tp.Y, dt)) _summonPvpHits.Add((owner, pvp, summon.Kind.Level, summon.Kind.Name));
                    continue;
                }
                summon.PlayerTarget = null;
            }
            if (!_maps.TryGetValue(mapId, out var monsters)) continue;
            var hits = new List<(SummonState, MonsterState)>();
            SummonRules.Step(summon, p.X, p.Y, monsters.Values.Where(m => !m.Guard).ToList(), dt, hits); // #108: não briga com guarda
            foreach (var (s, target) in hits)
                if (MonsterBrain.ApplyDamage(target, SummonRules.Damage(s.Kind.Level, target.Level), s.Id))
                {
                    _summonKills.Add(new SummonKill(owner, mapId, target.Level, target.Name, target.X, target.Y, s.Kind.Name));
                    MonsterKilled?.Invoke(mapId, target.SpawnId, owner);
                }
        }
    }

    /// <summary>Um monstro bateu numa invocação. Devolve true se a invocação foi a alvo (mesmo que tenha errado).</summary>
    private bool HitSummonLocked(Guid targetId, MonsterAttackIntent attack, Dictionary<int, MonsterState> monsters)
    {
        foreach (var (owner, (summon, _)) in _summons.ToList())
        {
            if (summon.Id != targetId) continue;
            summon.Hp -= CombatFormulas.MonsterDamage(attack.Sheet, SummonRules.Defense(summon.Kind.Level), _random); // #112
            if (summon.Hp <= 0)
            {
                _summons.Remove(owner);
                foreach (var m in monsters.Values.Where(m => m.Target == summon.Id)) (m.Target, m.Returning) = (null, true);
                if (_players.TryGetValue(owner, out var p) && p.PendingChat.Count < MaxPendingChat)
                    p.PendingChat.Add(new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"Sua invocação ({summon.Kind.Name}) caiu."));
            }
            return true;
        }
        return false;
    }

    private List<SummonView> SummonsNearLocked(Guid viewerId)
    {
        if (!_players.TryGetValue(viewerId, out var viewer)) return [];
        return _summons
            .Where(e => e.Value.MapId == viewer.MapId
                        && (e.Value.State.X - viewer.X) * (e.Value.State.X - viewer.X) + (e.Value.State.Y - viewer.Y) * (e.Value.State.Y - viewer.Y) <= PlayerViewRange * PlayerViewRange)
            .Select(e => new SummonView(e.Value.State.Id, _players.TryGetValue(e.Key, out var o) ? o.Name : "", e.Value.State.Kind.Name, e.Value.State.Kind.Level,
                e.Value.State.X, e.Value.State.Y, e.Value.State.Hp, e.Value.State.MaxHp, e.Value.State.Moving, e.Key == viewerId))
            .ToList();
    }

    private Presence GetOrAddPresence(Guid characterId)
    {
        if (!_players.TryGetValue(characterId, out var p))
        {
            p = new Presence { CharacterId = characterId, LastSeen = _clock() };
            _players[characterId] = p;
        }
        return p;
    }

    private static MonsterView View(MonsterState m, Guid viewer) => new(
        m.SpawnId, m.Name, m.Level, m.X, m.Y, m.Hp, m.MaxHp, m.Alive, m.Moving, viewer != Guid.Empty && m.Target == viewer);
}

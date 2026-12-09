// Sonda de teste ao vivo (só de teste, fora do projeto): fala com o servidor ligado pelo mesmo ServerConnection do cliente.
using System.Text.RegularExpressions;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

var mode = args.Length > 0 ? args[0] : "tudo";
var seedSrc = File.ReadAllText(@"C:\MUClassicEvolution\Server\src\MuClassicEvolution.Server.Host\DevelopmentSeed.cs");
var pass = Regex.Match(seedSrc, "TestPassword = \"([^\"]+)\"").Groups[1].Value; // nunca impresso
const string User = "novato";

string T(float x, float y) => $"({(int)(x / 8)}, {(int)(y / 8)}) [{x:0},{y:0}] parede={MapObstacles.IsBlocked(1, x, y)} segura={PkRules.IsSafe(1, x, y)}";
void Log(string s) { Console.WriteLine($"{DateTime.Now:HH:mm:ss} {s}"); }

var lastEnter = (X: 0, Y: 0);
var seedChar = Regex.Match(seedSrc, "TestCharacterName = \"([^\"]+)\"").Groups[1].Value;
var seedUser = Regex.Match(seedSrc, "TestUsername = \"([^\"]+)\"").Groups[1].Value;
async Task<ServerConnection> Open(string name, string? user = null)
{
    var c = new ServerConnection { KnownServerPublicKey = ServerConnection.LocalServerPublicKey() };
    var (ok, msg) = await c.ConnectAsync("127.0.0.1", 55901, 1);
    if (!ok) throw new Exception("conexão: " + msg);
    var (lok, lmsg, chars) = await c.SendLoginAsync(user ?? User, pass);
    if (!lok) throw new Exception("login falhou: " + lmsg);
    Log("personagens da conta: " + string.Join(", ", chars.Select(ch => $"{ch.Name} nv {ch.Level}")));
    var e = await c.SendEnterWorldAsync(name);
    lastEnter = (e.PositionX, e.PositionY);
    Log($"ENTRAR {name}: ok={e.Success} mapa={e.MapId} {e.MapName} pos {T(e.PositionX, e.PositionY)}");
    return c;
}

// caminho a pé pela grade do servidor (células de 4), do ponto até uma célula livre a até 'range' do alvo
List<(int X, int Y)>? Path(int fx, int fy, int tx, int ty, int range)
{
    int n = MapObstacles.GridSize(1), C = MapObstacles.Cell;
    bool Free(int gx, int gy) => gx >= 0 && gy >= 0 && gx < n && gy < n && !MapObstacles.IsBlocked(1, gx * C + C / 2, gy * C + C / 2);
    var start = (fx / C, fy / C);
    var prev = new Dictionary<(int, int), (int, int)>();
    var q = new Queue<(int, int)>(); q.Enqueue(start); prev[start] = start;
    while (q.Count > 0)
    {
        var (gx, gy) = q.Dequeue();
        int cx = gx * C + C / 2, cy = gy * C + C / 2;
        if ((cx - tx) * (cx - tx) + (cy - ty) * (cy - ty) <= range * range)
        {
            var path = new List<(int, int)>(); var cur = (gx, gy);
            while (cur != start) { path.Add((cur.Item1 * C + C / 2, cur.Item2 * C + C / 2)); cur = prev[cur]; }
            path.Reverse(); return path;
        }
        foreach (var nb in new[] { (gx + 1, gy), (gx - 1, gy), (gx, gy + 1), (gx, gy - 1) })
            if (!prev.ContainsKey(nb) && Free(nb.Item1, nb.Item2)) { prev[nb] = (gx, gy); q.Enqueue(nb); }
    }
    return null;
}

async Task<(int X, int Y)> Walk(ServerConnection c, (int X, int Y) from, int tx, int ty, int range, string label)
{
    var path = Path(from.X, from.Y, tx, ty, range);
    if (path is null && range <= 2) path = Path(from.X, from.Y, tx, ty, 12); // destino em parede (restaurar): chega perto e dá o último passo
    if (path is null) { Log($"{label}: SEM CAMINHO a pé pela grade"); return from; }
    var at = from; var last = from;
    for (var i = 0; i < path.Count; i++)
    {
        var p = path[i];
        var far = Math.Sqrt((p.X - last.X) * (p.X - last.X) + (p.Y - last.Y) * (p.Y - last.Y));
        if (far >= 36 || i == path.Count - 1)
        {
            var r = await c.SendMoveAsync(p.X, p.Y);
            if (!r.Success) { Log($"{label}: movimento recusado: {r.Message}"); return (r.ActualX, r.ActualY); }
            last = (r.ActualX, r.ActualY); at = last;
            await c.SendGetMonstersAsync();
        }
    }
    if (range <= 2 && (at.X != tx || at.Y != ty)) { var f = await c.SendMoveAsync(tx, ty); if (f.Success) at = (f.ActualX, f.ActualY); }
    Log($"{label}: chegou a {T(at.X, at.Y)} ({path.Count} células)");
    return at;
}

if (mode == "selchar")
{
    // Selecionar personagem (Diretor, 2026-12-09): A (conta novato) sai do mundo sem fechar a conexão e troca de personagem;
    // B (conta do seed) só observa se A some da visão. Mexe só na posição do TesteNovato (dá uns passos e volta).
    var problems = 0;
    void Check(bool ok, string what) { if (!ok) problems++; Log($"{(ok ? "OK  " : "ERRO")} {what}"); }
    var a = await Open("TesteNovato"); var aStart = lastEnter;
    var b = await Open(seedChar, seedUser);
    async Task<bool> BSees(string name) => (await b.SendGetMonstersAsync()).Players.Any(p => p.Name == name);

    var aAt = await Walk(a, aStart, aStart.X + 24, aStart.Y, 4, "A anda um pouco");
    var inv0 = await a.SendGetInventoryAsync();
    Log($"A antes de sair: pos {T(aAt.X, aAt.Y)} Zen {inv0.Inventory.Zen}");
    await a.SendGetMonstersAsync();
    Log($"B vê TesteNovato antes da saída: {await BSees("TesteNovato")}");

    var leave = await a.SendLeaveWorldAsync();
    Check(leave.Success, $"sair do mundo: '{leave.Message}', lista: {string.Join(", ", leave.Characters.Select(ch => $"{ch.Name} nv {ch.Level}"))}");
    Check(leave.Characters.Any(ch => ch.Name == "TesteNovato") && leave.Characters.Any(ch => ch.Name == "TesteVeterano") && leave.Characters.All(ch => ch.Name != seedChar),
        "a lista é só da conta da conexão");
    var leftAt = DateTime.Now;
    var again = await a.SendLeaveWorldAsync();
    Check(!again.Success && again.Characters.Any(ch => ch.Name == "TesteNovato"), $"sair de novo (sem personagem) recusado, com a lista da conta: '{again.Message}'");
    var move = await a.SendMoveAsync(aAt.X + 8, aAt.Y);
    Check(!move.Success, $"andar depois de sair recusado: '{move.Message}'");
    var inv = await a.SendGetInventoryAsync();
    Check(!inv.Success, $"inventário depois de sair recusado: '{inv.Message}'");
    var mon = await a.SendGetMonstersAsync();
    Check(!mon.Success, "consulta do mundo depois de sair recusada");
    var create = await a.SendCharacterCreateAsync("x!", 1); // nome inválido de propósito: nada é criado
    Check(!create.Success && !create.Message.Contains("autenticado"), $"criar personagem segue autenticado (recusa só pelo nome): '{create.Message}'");

    var other = await a.SendEnterWorldAsync(seedChar);
    Check(!other.Success, $"entrar com personagem de OUTRA conta recusado: '{other.Message}'");
    var vet = await a.SendEnterWorldAsync("TesteVeterano");
    Check(vet.Success, $"entrar com TesteVeterano na mesma conexão: '{vet.Message}' mapa {vet.MapId} pos {T(vet.PositionX, vet.PositionY)}");
    var twice = await a.SendEnterWorldAsync("TesteNovato");
    Check(!twice.Success, $"entrar de novo sem sair recusado: '{twice.Message}'");
    var relogin = await a.SendLoginAsync(seedUser, pass);
    Check(!relogin.Success && relogin.Characters.Count == 0, $"login de outra conta com personagem no mundo recusado: '{relogin.Message}'");
    var invVet = await a.SendGetInventoryAsync();
    Check(invVet.Success, $"inventário agora é do TesteVeterano (Zen {invVet.Inventory.Zen})");

    // B: em quanto tempo o TesteNovato some da visão (a desconexão leva até 6 s — MonsterWorld.PresenceTimeout)
    double? goneAfter = null;
    for (var i = 0; i < 24 && goneAfter is null; i++)
    {
        await a.SendGetMonstersAsync();
        if (!await BSees("TesteNovato")) goneAfter = (DateTime.Now - leftAt).TotalSeconds;
        else await Task.Delay(500);
    }
    Check(goneAfter is not null, $"TesteNovato sumiu da visão de B depois de {goneAfter:0.0} s da saída");

    var back = await a.SendLeaveWorldAsync();
    Check(back.Success, "sair do TesteVeterano");
    var nov = await a.SendEnterWorldAsync("TesteNovato");
    Check(nov.Success && nov.PositionX == aAt.X && nov.PositionY == aAt.Y, $"TesteNovato volta onde saiu: {T(nov.PositionX, nov.PositionY)} (saiu em {T(aAt.X, aAt.Y)})");
    var inv2 = await a.SendGetInventoryAsync();
    Check(inv2.Success && inv2.Inventory.Zen == inv0.Inventory.Zen, $"Zen do TesteNovato igual: {inv2.Inventory.Zen} (antes {inv0.Inventory.Zen})");

    await Walk(a, (nov.PositionX, nov.PositionY), aStart.X, aStart.Y, 2, "A volta ao ponto de partida");
    a.Dispose(); // e cai a conexão com o personagem dentro: o fim da conexão usa o mesmo caminho
    b.Dispose();
    Log(problems == 0 ? "SELCHAR: tudo certo" : $"SELCHAR: {problems} problema(s)");
    return;
}

if (mode == "monstros")
{
    // observa os monstros de Lorencia por N segundos: algum na zona segura ou em célula de parede? algum cruzou parede entre duas amostras?
    var c = await Open(args.Length > 1 ? args[1] : "TesteVeterano");
    var secs = args.Length > 2 ? int.Parse(args[2]) : 120;
    var last = new Dictionary<int, (float X, float Y)>();
    int samples = 0, inTown = 0, inWall = 0, crossed = 0; var bad = new List<string>();
    var end = DateTime.Now.AddSeconds(secs);
    while (DateTime.Now < end)
    {
        var r = await c.SendGetMonstersAsync();
        samples++;
        foreach (var m in r.Monsters.Where(m => m.Alive))
        {
            var guard = m.Name.StartsWith("Guarda");
            if (!guard && PkRules.IsSafe(1, m.X, m.Y)) { inTown++; bad.Add($"na cidade: {m.Name} {m.SpawnId} {T(m.X, m.Y)}"); }
            if (MapObstacles.IsBlocked(1, m.X, m.Y)) { inWall++; bad.Add($"em parede: {m.Name} {m.SpawnId} {T(m.X, m.Y)}"); }
            if (last.TryGetValue(m.SpawnId, out var p))
            {
                var steps = (int)Math.Ceiling(Math.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Y - p.Y) * (m.Y - p.Y)) / 1.0);
                if (steps is > 0 and < 200)
                    for (var s = 1; s < steps; s++)
                    {
                        var (x, y) = (p.X + (m.X - p.X) * s / steps, p.Y + (m.Y - p.Y) * s / steps);
                        if (MapObstacles.IsBlocked(1, x, y)) { crossed++; bad.Add($"cruzou parede: {m.Name} {m.SpawnId} de {T(p.X, p.Y)} a {T(m.X, m.Y)}"); break; }
                    }
            }
            last[m.SpawnId] = (m.X, m.Y);
        }
        if (samples == 1)
        {
            Log($"monstros no mapa: {r.Monsters.Count}, vivos {r.Monsters.Count(m => m.Alive)}");
            foreach (var g in r.Monsters.Where(m => m.Name.StartsWith("Guarda"))) Log($"  guarda {g.SpawnId}: {T(g.X, g.Y)}");
            foreach (var (hx, hy, nome) in new[] { (133, 88, "cabeceira sul"), (134, 167, "cabeceira norte"), (95, 127, "cabeceira oeste"), (173, 128, "cabeceira leste") })
            {
                var near = r.Monsters.Where(m => m.Alive && !m.Name.StartsWith("Guarda") && Math.Abs(m.X / 8 - hx) <= 25 && Math.Abs(m.Y / 8 - hy) <= 25).ToList();
                Log($"  {nome}: {near.Count} monstros a até 25 tiles: {string.Join(", ", near.GroupBy(m => m.Name).Select(g => g.Key + " x" + g.Count()))}");
            }
        }
        await Task.Delay(1000);
    }
    Log($"amostras {samples}; na cidade {inTown}; em parede {inWall}; cruzaram parede {crossed}");
    foreach (var b in bad.Distinct().Take(30)) Log("  " + b);
    return;
}

if (mode == "offline")
{
    // Sem servidor: o catálogo e o cérebro dos monstros compilados do projeto (os mesmos do servidor e do modo offline do cliente).
    var spawns = MonsterCatalog.SpawnsByMap[1];
    Log($"Lorencia: {spawns.Count} lugares de monstro (com guardas)");
    foreach (var g in spawns.Where(s => s.Guard)) Log($"  guarda {g.SpawnId}: {T(g.HomeX, g.HomeY)} livre r4={Enumerable.Range(-4, 9).All(dx => Enumerable.Range(-4, 9).All(dy => !MapObstacles.IsBlocked(1, g.HomeX + dx, g.HomeY + dy)))}");
    var states = spawns.Select(MonsterState.FromTemplate).ToList();
    var rnd = new Random(1);
    var blocked = MapObstacles.For(1);
    int inTown = 0, inWall = 0, crossed = 0; var bad = new List<string>();
    foreach (var s in states.Where(s => !s.Guard))
    {
        if (PkRules.IsSafe(1, s.X, s.Y)) bad.Add($"nasce na cidade: {s.Name} {T(s.X, s.Y)}");
        if (MapObstacles.IsBlocked(1, s.X, s.Y)) bad.Add($"nasce em parede: {s.Name} {T(s.X, s.Y)}");
    }
    var attacks = new List<MonsterAttackIntent>();
    var entered = new HashSet<string>(); var oldRect = new HashSet<string>(); var deepest = float.MaxValue;
    for (var tick = 0; tick < 120 * 10; tick++) // 120 s a 10 passos por segundo
    {
        foreach (var m in states)
        {
            var (px, py) = (m.X, m.Y);
            MonsterBrain.Step(m, 0.1, Array.Empty<BrainTarget>(), rnd, attacks, blocked);
            var d = Math.Sqrt((m.X - px) * (m.X - px) + (m.Y - py) * (m.Y - py));
            var steps = (int)Math.Ceiling(d);
            for (var i = 1; i < steps; i++)
                if (MapObstacles.IsBlocked(1, px + (m.X - px) * i / steps, py + (m.Y - py) * i / steps)) { crossed++; break; }
        }
        MonsterBrain.Separate(states, 0.1, blocked);
        foreach (var m in states.Where(m => !m.Guard))
        {
            if (PkRules.IsSafe(1, m.X, m.Y)) { inTown++; entered.Add($"{m.Name} #{m.SpawnId} casa {T(m.HomeX, m.HomeY)}"); deepest = Math.Min(deepest, m.Y); }
            if (m.X >= 95 * 8 && m.X <= 172 * 8 + 7 && m.Y >= 89 * 8 && m.Y <= 147 * 8 + 7) oldRect.Add($"{m.Name} #{m.SpawnId}");
            if (MapObstacles.IsBlocked(1, m.X, m.Y)) { inWall++; bad.Add($"em parede: {m.Name} {T(m.X, m.Y)}"); }
        }
    }
    Log($"120 s simulados, {states.Count} monstros: na cidade {inTown}, em parede {inWall}, passos que cruzaram parede {crossed}");
    foreach (var b in bad.Distinct().Take(20)) Log("  " + b);
    Log($"monstros que pisaram na zona nova: {entered.Count}: {string.Join("; ", entered)}");
    Log($"monstros que pisariam no retângulo antigo (mesma grade, mesma simulação): {oldRect.Count}");
    foreach (var (hx, hy, nome) in new[] { (133, 88, "cabeceira sul"), (134, 167, "cabeceira norte"), (95, 127, "cabeceira oeste"), (173, 128, "cabeceira leste") })
    {
        var near = states.Where(m => !m.Guard && Math.Abs(m.HomeX / 8 - hx) <= 25 && Math.Abs(m.HomeY / 8 - hy) <= 25).ToList();
        Log($"  {nome}: {near.Count} lugares de monstro a até 25 tiles: {string.Join(", ", near.GroupBy(m => m.Name).Select(g => g.Key + " x" + g.Count()))}");
    }
    var sp = MapCatalog.LorenciaSpawn;
    Log($"nascimento {T(sp.X, sp.Y)}; RespawnPoint(1) = {MapCatalog.RespawnPoint(1)}; /move lorencia = {string.Join(" ", MapTravelRules.MoveTargets.Where(t => t.MapId == 1).Select(t => $"({t.X},{t.Y})"))}");
    foreach (var g in MapTravelRules.Gates.Where(g => g.ToMap == 1)) Log($"  chegada vinda do mapa {g.FromMap}: {T(g.ToX, g.ToY)}");
    foreach (var n in ShopCatalog.Npcs.Values.Where(n => n.MapId == 1))
    {
        var p = Path(MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y, n.X, n.Y, ShopCatalog.InteractRange);
        Log($"  NPC {n.Name} {T(n.X, n.Y)}: caminho a pé até o alcance de fala = {(p is null ? "NÃO" : p.Count + " células")}");
    }
    // personagem salvo onde hoje é parede: os pontos antigos que viraram parede
    foreach (var (x, y, nome) in new[] { (MapCatalog.FromTile(142), MapCatalog.FromTile(126), "nascimento antigo (142,126)"), (MapCatalog.FromTile(142), MapCatalog.FromTile(141), "seed antigo (142,141)") })
        Log($"  {nome}: {T(x, y)}");
    return;
}

if (mode == "morte")
{
    var c = await Open("TesteNovato"); var start = lastEnter; var at = start;
    var r0 = await c.SendGetMonstersAsync();
    var spawn = MapCatalog.LorenciaSpawn;
    var strong = r0.Monsters.Where(m => m.Alive && !m.Name.StartsWith("Guarda") && !PkRules.IsSafe(1, m.X, m.Y)).OrderByDescending(m => m.Level)
        .ThenBy(m => (m.X - spawn.X) * (m.X - spawn.X) + (m.Y - spawn.Y) * (m.Y - spawn.Y)).Where(m => m.Level <= 40).Take(1).ToList();
    var target = strong.Count > 0 ? strong[0] : r0.Monsters.First(m => m.Alive && !m.Name.StartsWith("Guarda"));
    Log($"alvo: {target.Name} nv {target.Level} em {T(target.X, target.Y)}");
    at = await Walk(c, at, (int)target.X, (int)target.Y, 10, "a pé até o monstro");
    (int MapId, int X, int Y)? died = null;
    var until = DateTime.Now.AddSeconds(240);
    var k = 0;
    while (DateTime.Now < until && died is null)
    {
        var r = await c.SendGetMonstersAsync();
        died = r.Died;
        if (died is not null) break;
        if (++k % 4 == 0)
        {
            var near = r.Monsters.Where(m => m.Alive && !m.Name.StartsWith("Guarda")).OrderBy(m => (m.X - at.X) * (m.X - at.X) + (m.Y - at.Y) * (m.Y - at.Y)).First();
            if (Math.Sqrt((near.X - at.X) * (near.X - at.X) + (near.Y - at.Y) * (near.Y - at.Y)) > 12) at = await Walk(c, at, (int)near.X, (int)near.Y, 8, "segue " + near.Name);
            if (k % 20 == 0) Log($"  HP {r.Hp}/{r.MaxHp} em {T(at.X, at.Y)}, perto de {near.Name} nv {near.Level}");
        }
        await Task.Delay(500);
    }
    if (died is { } d)
    {
        Log($"MORREU; o servidor manda renascer em mapa {d.MapId} {T(d.X, d.Y)}");
        await Task.Delay(6000);
        var r = await c.SendGetMonstersAsync();
        var m2 = await c.SendMoveAsync(d.X, d.Y);
        Log($"depois de renascer: HP {r.Hp}/{r.MaxHp}; posição no servidor {T(m2.ActualX, m2.ActualY)} ok={m2.Success} '{m2.Message}'");
        at = (m2.ActualX, m2.ActualY);
    }
    else Log("não morreu em 240 s");
    at = await Walk(c, at, start.X, start.Y, 2, "volta ao ponto de partida");
    var fin = await c.SendGetMonstersAsync();
    Log($"FIM TesteNovato em {T(at.X, at.Y)} HP {fin.Hp}/{fin.MaxHp}");
    c.Dispose();
    return;
}

if (mode == "pvp")
{
    var a = await Open("TesteNovato"); var aStart = lastEnter;
    var b = await Open(seedChar, seedUser); var bStart = lastEnter;
    var spawn = MapCatalog.LorenciaSpawn;
    async Task<(int, int)> Put(ServerConnection c, (int X, int Y) from, int x, int y, string who) { var p = await Walk(c, from, x, y, 2, who); await a.SendGetMonstersAsync(); await b.SendGetMonstersAsync(); return p; }
    var pa = await Put(a, aStart, spawn.X, spawn.Y, "A ao nascimento");
    var pb = await Put(b, bStart, spawn.X + 16, spawn.Y, "B ao lado");
    var r1 = await a.SendAttackPlayerAsync(seedChar);
    Log($"A ataca B, os dois na cidade: ok={r1.Success} '{r1.Message}' dano={r1.DamageDealt}");
    var stb = await b.SendGetMonstersAsync();
    pa = await Put(a, pa, MapCatalog.FromTile(133), MapCatalog.FromTile(89), "A na cabeceira sul (dentro)");
    pb = await Put(b, pb, MapCatalog.FromTile(133), MapCatalog.FromTile(87), "B logo depois da ponte (fora)");
    var r2 = await a.SendAttackPlayerAsync(seedChar);
    Log($"A (dentro, cabeceira) ataca B (fora): ok={r2.Success} '{r2.Message}' dano={r2.DamageDealt}");
    var r3 = await b.SendAttackPlayerAsync("TesteNovato");
    Log($"B (fora) ataca A (dentro, cabeceira): ok={r3.Success} '{r3.Message}' dano={r3.DamageDealt}");
    Log("(ataque com os dois fora NÃO feito: o golpe dá legítima defesa e mexe no HP; matar daria PK gravado)");
    await Put(a, pa, aStart.X, aStart.Y, "A volta ao ponto de partida");
    await Put(b, pb, bStart.X, bStart.Y, "B volta ao ponto de partida");
    a.Dispose(); b.Dispose();
    return;
}

if (mode == "posicoes")
{
    foreach (var n in new[] { "TesteNovato", "TesteVeterano" }) { using var c = await Open(n); }
    return;
}

if (mode == "emendas")
{
    // andar x correr nas emendas ponte/cidade, varrendo em passos de 0,05 unidade (o cliente usa posição fracionária)
    foreach (var (fx, fy, tx, ty, nome) in new[] {
        (134f * 8, 100f * 8, 134f * 8, 110f * 8, "sul"), (134f * 8, 146f * 8, 134f * 8, 156f * 8, "norte"),
        (106f * 8, 128f * 8, 116f * 8, 128f * 8, "oeste"), (151f * 8, 128f * 8, 161f * 8, 128f * 8, "leste") })
    {
        var steps = (int)(Math.Max(Math.Abs(tx - fx), Math.Abs(ty - fy)) / 0.05f);
        var flips = 0; var prev = MovementRules.WalksAt(1, fx, fy); var outside = new List<string>();
        for (var i = 1; i <= steps; i++)
        {
            float x = fx + (tx - fx) * i / steps, y = fy + (ty - fy) * i / steps;
            var w = MovementRules.WalksAt(1, x, y);
            if (w != prev) flips++;
            if (!w && outside.Count < 3) outside.Add($"{x:0.00},{y:0.00}");
            prev = w;
        }
        Log($"emenda {nome}: trocas andar/correr = {flips}; pontos sem zona: {(outside.Count == 0 ? "nenhum" : string.Join(" ", outside))}");
    }
    foreach (var (x, y, nome) in new[] { (133, 89, "cabeceira sul (dentro)"), (133, 88, "depois da ponte sul"), (134, 166, "cabeceira norte"), (134, 167, "depois da norte"),
        (96, 127, "cabeceira oeste"), (95, 127, "depois da oeste"), (172, 128, "cabeceira leste"), (173, 128, "depois da leste") })
        Log($"  {nome}: anda={MovementRules.WalksAt(1, MapCatalog.FromTile(x), MapCatalog.FromTile(y))}");
    return;
}

if (mode == "zen")
{
    // Drop de Zen (Diretor, 2026-12-09): A = TesteVeterano mata e pega; B = personagem do seed (outra conta) tenta pegar.
    var kills = args.Length > 1 ? int.Parse(args[1]) : 40;
    var a = await Open("TesteVeterano"); var aStart = lastEnter; var aAt = aStart;
    var b = await Open(seedChar, seedUser); var bStart = lastEnter; var bAt = bStart;
    async Task<long> ZenOf(ServerConnection c) => (await c.SendGetInventoryAsync()).Inventory.Zen;
    async Task<(int Level, long Xp)> XpOf(ServerConnection c) { var s = (await c.SendGetCharacterStatsAsync()).Stats; return s is { } st ? (st.Level, st.Experience) : (0, 0); }
    var aZen0 = await ZenOf(a); var bZen0 = await ZenOf(b); var aXp0 = await XpOf(a); var bXp0 = await XpOf(b);
    Log($"INÍCIO A Zen {aZen0} nv/XP {aXp0} em {T(aAt.X, aAt.Y)}; B Zen {bZen0} nv/XP {bXp0} em {T(bAt.X, bAt.Y)}");
    bAt = await Walk(b, bAt, aAt.X, aAt.Y, 12, "B até A");

    async Task<List<GroundItemData>> Ground(ServerConnection c) => (await c.SendGetGroundItemsAsync()).Items;
    // mata o monstro fraco mais perto (fora da cidade); devolve (zen, novas entradas no chão, posição do monstro)
    async Task<(long Zen, List<GroundItemData> New, (int X, int Y) Spot, string Name)?> KillOne()
    {
        var r = await a.SendGetMonstersAsync();
        var target = r.Monsters.Where(m => m.Alive && !m.Name.StartsWith("Guarda") && !PkRules.IsSafe(1, m.X, m.Y))
            .OrderBy(m => (m.X - aAt.X) * (m.X - aAt.X) + (m.Y - aAt.Y) * (m.Y - aAt.Y)).FirstOrDefault();
        if (target.Name is null) return null;
        for (var tries = 0; tries < 30; tries++)
        {
            var near = (await a.SendGetMonstersAsync()).Monsters.FirstOrDefault(m => m.SpawnId == target.SpawnId);
            if (!near.Alive) return null;
            if (Math.Sqrt((near.X - aAt.X) * (near.X - aAt.X) + (near.Y - aAt.Y) * (near.Y - aAt.Y)) > 25)
                aAt = await Walk(a, aAt, (int)near.X, (int)near.Y, 16, "A segue " + near.Name);
            var before = (await Ground(a)).Select(g => g.GroundId).ToHashSet(); // logo antes do golpe: a lista é só do que está perto
            await b.SendGetMonstersAsync(); // B segue presente no mundo
            var hit = await a.SendAttackMonsterAsync(target.SpawnId);
            if (hit.Success && hit.MonsterKilled)
            {
                var after = await Ground(a);
                var fresh = after.Where(g => !before.Contains(g.GroundId)).ToList();
                var dead = (await a.SendGetMonstersAsync()).Monsters.First(m => m.SpawnId == target.SpawnId);
                if (hit.ZenGained > 0 && !fresh.Any(g => g.TemplateId == ItemCatalog.ZenTemplateId && g.Quantity == hit.ZenGained))
                    Log($"  ERRO: abate disse {hit.ZenGained} Zen e a pilha não está na lista");
                return (hit.ZenGained, fresh, ((int)dead.X, (int)dead.Y), target.Name + " nv " + target.Level + " '" + hit.Message + "'");
            }
            await Task.Delay(350);
        }
        return null;
    }
    async Task<(bool Ok, string Msg, long Gain, long BGain)> Pick(ServerConnection c, Guid id)
    {
        var z0a = await ZenOf(a); var z0b = await ZenOf(b);
        var r = await c.SendPickUpItemAsync(id);
        return (r.Success, r.Message, await ZenOf(a) - z0a, await ZenOf(b) - z0b);
    }

    int withItem = 0, withZen = 0, nothing = 0, both = 0; long zenDropped = 0, zenPicked = 0, xp = 0;
    var reservationDone = false; var lateDone = false; GroundItemData? leftBehind = null; DateTime leftAt = default;
    for (var k = 0; k < kills; k++)
    {
        var kill = await KillOne();
        if (kill is not { } kv) { k--; await Task.Delay(500); continue; }
        var zenPile = kv.New.FirstOrDefault(g => g.TemplateId == ItemCatalog.ZenTemplateId);
        var items = kv.New.Count(g => g.TemplateId != ItemCatalog.ZenTemplateId);
        if (items > 0 && zenPile.GroundId != Guid.Empty) both++;
        else if (items > 0) withItem++;
        else if (zenPile.GroundId != Guid.Empty) withZen++;
        else nothing++;
        if (zenPile.GroundId == Guid.Empty) continue;
        zenDropped += zenPile.Quantity;
        aAt = await Walk(a, aAt, zenPile.X, zenPile.Y, 2, "A até a pilha");
        if (!reservationDone)
        {
            Log($"abate {k + 1}: {kv.Name}; Zen de A depois do abate (antes de pegar) = {await ZenOf(a)} (início {aZen0})");
            bAt = await Walk(b, bAt, zenPile.X, zenPile.Y, 2, "B até a pilha");
            var bTry = await Pick(b, zenPile.GroundId);
            Log($"  B (outra conta, sem party) pega antes de 15 s: ok={bTry.Ok} '{bTry.Msg}' (Zen de B +{bTry.BGain})");
            var aTry = await Pick(a, zenPile.GroundId);
            Log($"  A pega: ok={aTry.Ok} '{aTry.Msg}'; pilha {zenPile.Quantity}, Zen de A +{aTry.Gain}");
            if (aTry.Ok) zenPicked += aTry.Gain;
            var again = await Pick(a, zenPile.GroundId);
            Log($"  A pega de novo: ok={again.Ok} '{again.Msg}' (+{again.Gain})");
            reservationDone = true;
            continue;
        }
        if (!lateDone)
        {
            bAt = await Walk(b, bAt, zenPile.X, zenPile.Y, 2, "B até a pilha");
            Log($"abate {k + 1}: pilha {zenPile.Quantity}; esperando 16 s para B pegar");
            await Task.Delay(16_000);
            var late = await Pick(b, zenPile.GroundId);
            Log($"  B pega depois de 16 s: ok={late.Ok} '{late.Msg}' (Zen de B +{late.BGain}, de A +{late.Gain})");
            lateDone = true;
            continue;
        }
        if (leftBehind is null) { leftBehind = zenPile; leftAt = DateTime.Now; Log($"abate {k + 1}: pilha de {zenPile.Quantity} deixada no chão para ver o sumiço"); continue; }
        var p = await Pick(a, zenPile.GroundId);
        if (!p.Ok || p.Gain != zenPile.Quantity) Log($"  ERRO ao pegar: ok={p.Ok} '{p.Msg}' pilha {zenPile.Quantity} ganho {p.Gain}");
        else zenPicked += p.Gain;
    }
    Log($"ABATES {kills}: só item {withItem}, só Zen {withZen}, nada {nothing}, item E Zen {both}; fração com Zen entre os sem item = {(withZen + nothing > 0 ? withZen / (double)(withZen + nothing) : 0):0.00}");
    Log($"Zen que caiu {zenDropped}; Zen que A pegou {zenPicked}");

    // Party (o Diretor tirou a divisão): B na party de A; antes dos 15 s B é recusado; A pega e fica com tudo, B não recebe nada.
    bAt = await Walk(b, bAt, aAt.X, aAt.Y, 20, "B perto de A");
    await a.SendGetMonstersAsync(); await b.SendGetMonstersAsync();
    var inv = await a.SendPartyAsync(1, seedChar);
    var aId = Guid.Empty;
    for (var i = 0; i < 10 && aId == Guid.Empty; i++) { var rb = await b.SendGetMonstersAsync(); if (rb.Invite is { } iv) aId = iv.InviterId; else await Task.Delay(300); }
    var acc = await b.SendPartyAsync(2, "", aId);
    Log($"PARTY: convite ok={inv.Success} '{inv.Message}'; aceite ok={acc.Success} '{acc.Message}'");
    if (acc.Success)
    {
        for (var tries = 0; tries < 30; tries++)
        {
            var kill = await KillOne();
            var pile = kill?.New.FirstOrDefault(g => g.TemplateId == ItemCatalog.ZenTemplateId) ?? default;
            if (pile.GroundId == Guid.Empty) continue;
            bAt = await Walk(b, bAt, pile.X, pile.Y, 2, "B até a pilha");
            var mate = await Pick(b, pile.GroundId);
            Log($"  colega de party B pega antes de 15 s: ok={mate.Ok} '{mate.Msg}' (B +{mate.BGain}, A +{mate.Gain})");
            aAt = await Walk(a, aAt, pile.X, pile.Y, 2, "A até a pilha");
            await b.SendGetMonstersAsync();
            var p = await Pick(a, pile.GroundId);
            var chatB = (await b.SendGetMonstersAsync()).Chat.Select(c => c.Text).Where(t => t.Contains("Zen")).ToList();
            Log($"  A pega pilha de {pile.Quantity} em party: ok={p.Ok} '{p.Msg}'; A +{p.Gain}, B +{p.BGain}; avisos de Zen em B: {chatB.Count}");
            break;
        }
        var leave = await b.SendPartyAsync(4);
        Log($"B sai da party: ok={leave.Success} '{leave.Message}'");
    }

    if (leftBehind is { } lb)
    {
        aAt = await Walk(a, aAt, lb.X, lb.Y, 10, "A perto da pilha deixada"); // a lista do chão é só do que está a até 450 unidades
        while ((await Ground(a)).Any(g => g.GroundId == lb.GroundId) && DateTime.Now - leftAt < TimeSpan.FromMinutes(4))
        {
            aAt = await Walk(a, aAt, lb.X, lb.Y, 10, "A perto da pilha deixada");
            await a.SendGetMonstersAsync(); await b.SendGetMonstersAsync();
            await Task.Delay(2000);
        }
        Log($"pilha deixada no chão: some da lista {(DateTime.Now - leftAt).TotalSeconds:0} s depois do abate (medido pela sonda; o abate foi antes)");
    }

    aAt = await Walk(a, aAt, aStart.X, aStart.Y, 2, "A volta ao ponto de partida");
    bAt = await Walk(b, bAt, bStart.X, bStart.Y, 2, "B volta ao ponto de partida");
    var aZen1 = await ZenOf(a); var bZen1 = await ZenOf(b); var aXp1 = await XpOf(a); var bXp1 = await XpOf(b);
    Log($"FIM A Zen {aZen0}->{aZen1} (+{aZen1 - aZen0}) nv/XP {aXp0}->{aXp1} em {T(aAt.X, aAt.Y)}; B Zen {bZen0}->{bZen1} (+{bZen1 - bZen0}) nv/XP {bXp0}->{bXp1} em {T(bAt.X, bAt.Y)}");
    a.Dispose(); b.Dispose();
    return;
}

// "tudo": o roteiro com o TesteNovato (nível 1)
{
    var c = await Open("TesteNovato");
    var start = lastEnter;
    var spawn = MapCatalog.LorenciaSpawn;
    Log($"nascimento do catálogo: {T(spawn.X, spawn.Y)}");
    var at = (X: 0, Y: 0);
    var inv = await c.SendGetInventoryAsync();
    Log($"Zen {inv.Inventory.Zen}; itens {inv.Inventory.Items.Count}");

    // /move lorencia
    var mv = await c.SendTravelAsync((byte)TravelKind.Move, 1);
    Log($"/move lorencia: ok={mv.Success} '{mv.Message}' → {T(mv.X, mv.Y)}");
    at = mv.Success ? (mv.X, mv.Y) : at;
    if (!mv.Success)
    {
        await c.SendLeaveWorldAsync(); // desde o "Selecionar personagem" o 1020 com personagem no mundo é recusado: sai antes
        var e = await c.SendEnterWorldAsync("TesteNovato"); at = (e.PositionX, e.PositionY);
    }
    await c.SendGetMonstersAsync();

    // O que o servidor aceita: um passo para dentro de parede (a fonte) e um salto maior que 50
    {
        var wall = (X: MapCatalog.FromTile(142), Y: MapCatalog.FromTile(126));
        var w = await c.SendMoveAsync(wall.X, wall.Y);
        Log($"passo para dentro da fonte {T(wall.X, wall.Y)} a {Math.Sqrt((wall.X - at.X) * (wall.X - at.X) + (wall.Y - at.Y) * (wall.Y - at.Y)):0} unidades: ok={w.Success} '{w.Message}' → {T(w.ActualX, w.ActualY)}");
        at = (w.ActualX, w.ActualY);
        var j = await c.SendMoveAsync(at.X + 120, at.Y);
        Log($"salto de 120 unidades: ok={j.Success} '{j.Message}'");
        var back = await c.SendMoveAsync(spawn.X, spawn.Y); at = (back.ActualX, back.ActualY);
    }
    // As quatro pontes: a pé até a cabeceira de fora e um tile além, e de volta ao nascimento
    foreach (var (hx, hy, ox, oy, nome) in new[] { (133, 89, 133, 87, "sul"), (134, 166, 134, 168, "norte"), (96, 127, 94, 127, "oeste"), (172, 128, 174, 128, "leste") })
    {
        at = await Walk(c, at, MapCatalog.FromTile(hx), MapCatalog.FromTile(hy), 3, $"ponte {nome}, cabeceira de fora");
        var o = await c.SendMoveAsync(MapCatalog.FromTile(ox), MapCatalog.FromTile(oy));
        Log($"  além da ponte {nome}: ok={o.Success} → {T(o.ActualX, o.ActualY)}; velocidade a pé ali (MovementRules) {MovementRules.SpeedAt(1, o.ActualX, o.ActualY)} m/s");
        at = (o.ActualX, o.ActualY);
        at = await Walk(c, at, spawn.X, spawn.Y, 3, $"volta da ponte {nome}");
    }

    // NPCs: de longe recusa; a pé até o alcance, aceita
    foreach (var id in new[] { 2, PetRules.TrainerNpcId, 1, ShopCatalog.ArmorerNpcId, 9 }) // o Armeiro (2026-12-09), ao lado do Hanzo
    {
        var npc = ShopCatalog.Npcs[id];
        var far = await c.SendGetShopAsync(id);
        var farBuy = id == 2 ? await c.SendBuyAsync(2, 35, 1) : default;
        if (id == 2) Log($"  Lumen de longe ({Math.Sqrt((at.X - npc.X) * (at.X - npc.X) + (at.Y - npc.Y) * (at.Y - npc.Y)):0} unidades): loja ok={far.Success}, compra ok={farBuy.Success} '{farBuy.Message}'");
        at = await Walk(c, at, npc.X, npc.Y, ShopCatalog.InteractRange - 4, $"a pé até {npc.Name} {T(npc.X, npc.Y)}");
        var shop = await c.SendGetShopAsync(id);
        Log($"  {npc.Name}: loja ok={shop.Success} itens={shop.Items.Count} '{shop.Message}'; distância {Math.Sqrt((at.X - npc.X) * (at.X - npc.X) + (at.Y - npc.Y) * (at.Y - npc.Y)):0.0}");
        if (id == 2)
        {
            var buy = await c.SendBuyAsync(2, 35, 1);
            Log($"  compra do Pergaminho de Retorno na Lumen: ok={buy.Success} '{buy.Message}'");
        }
        if (id == PetRules.TrainerNpcId)
        {
            var tr = await c.SendTrainerAsync(id, 0);
            Log($"  Treinador (ação 0): ok={tr.Success} '{tr.Message}'");
        }
    }

    // Pergaminho de Retorno, usado fora da cidade (na ponte sul, depois da cabeceira)
    at = await Walk(c, at, MapCatalog.FromTile(133), MapCatalog.FromTile(84), 6, "a pé até depois da ponte sul");
    var bag = await c.SendGetInventoryAsync();
    var scroll = bag.Inventory.Items.FirstOrDefault(i => i.TemplateId == 35);
    if (scroll.ItemId != Guid.Empty)
    {
        var use = await c.SendUseItemAsync(scroll.ItemId);
        await Task.Delay(300);
        var r = await c.SendGetMonstersAsync();
        var e = r.Teleport;
        Log($"Pergaminho de Retorno: ok={use.Success} '{use.Message}' teleporte={(e is { } t ? T(t.X, t.Y) : "nenhum")}");
        if (e is { } tt) at = (tt.X, tt.Y);
    }
    else Log("Pergaminho de Retorno: sem pergaminho na bolsa (compra falhou)");

    // Morrer e renascer: vai até os Bull Fighters do sul e espera
    at = await Walk(c, at, MapCatalog.FromTile(133), MapCatalog.FromTile(70), 6, "a pé até o campo sul");
    var until = DateTime.Now.AddSeconds(150);
    (int MapId, int X, int Y)? died = null;
    var hunt = 0;
    while (DateTime.Now < until && died is null)
    {
        var r = await c.SendGetMonstersAsync();
        died = r.Died;
        if (died is null && ++hunt % 5 == 0)
        {
            var target = r.Monsters.Where(m => m.Alive && !m.Name.StartsWith("Guarda")).OrderBy(m => (m.X - at.X) * (m.X - at.X) + (m.Y - at.Y) * (m.Y - at.Y)).FirstOrDefault();
            if (target.Name is not null && Math.Abs(target.X - at.X) + Math.Abs(target.Y - at.Y) > 20)
            {
                var step = await c.SendMoveAsync((int)target.X, (int)target.Y);
                at = (step.ActualX, step.ActualY);
            }
            Log($"  HP {r.Hp}/{r.MaxHp} em {T(at.X, at.Y)}");
        }
        await Task.Delay(500);
    }
    if (died is { } d)
    {
        Log($"MORREU; renasce em mapa {d.MapId} {T(d.X, d.Y)}");
        await Task.Delay(6000);
        var r = await c.SendGetMonstersAsync();
        var e2 = await c.SendMoveAsync(d.X, d.Y);
        Log($"depois de renascer, o servidor tem {T(e2.ActualX, e2.ActualY)} ok={e2.Success} '{e2.Message}'");
    }
    else Log("não morreu em 150 s");
    // sobrou pergaminho? vende de volta
    var left = (await c.SendGetInventoryAsync()).Inventory.Items.Where(i => i.TemplateId == 35).ToList();
    if (left.Count > 0)
    {
        var lumen = ShopCatalog.Npcs[2];
        var cur = await c.SendMoveAsync(spawn.X, spawn.Y); at = (cur.ActualX, cur.ActualY);
        at = await Walk(c, at, lumen.X, lumen.Y, ShopCatalog.InteractRange - 4, "a pé até a Lumen para vender o pergaminho que sobrou");
        foreach (var it in left) { var sell = await c.SendSellAsync(2, it.ItemId); Log($"  venda do pergaminho: ok={sell.Success} '{sell.Message}'"); }
    }
    // volta ao lugar de antes
    var now = await c.SendMoveAsync(at.X, at.Y); at = (now.ActualX, now.ActualY);
    if (Math.Abs(at.X - spawn.X) + Math.Abs(at.Y - spawn.Y) > 400) { var r0 = await c.SendTravelAsync((byte)TravelKind.Move, 1); if (r0.Success) at = (r0.X, r0.Y); }
    at = await Walk(c, at, start.X, start.Y, 2, "volta ao ponto de partida");
    var fin = await c.SendGetInventoryAsync();
    Log($"FIM TesteNovato em {T(at.X, at.Y)} (começou em {T(start.X, start.Y)}); Zen {fin.Inventory.Zen}; itens {fin.Inventory.Items.Count}");
    c.Dispose();
}

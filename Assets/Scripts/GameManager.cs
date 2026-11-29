using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// ---------- Tower settings ----------
// One of these for each kind of tower. You can change the numbers in the Inspector.
[System.Serializable]
public class TowerType
{
    public string name = "Tower";
    public string info = "";             // short text for the help box
    public int cost = 50;                // gold to build
    public float height = 2f;            // how tall the tower is
    public float fireCooldown = 1f;      // seconds between shots (small number = shoots faster)
    public float projectileSpeed = 15f;  // how fast the ball leaves the tower
    public int damage = 1;               // damage per hit (armor takes some away)
    public float range = 12f;            // how far the tower can see enemies
    public bool highArc = false;         // true = lob the ball high (Mortar)
    public float splashRadius = 0f;      // more than 0 = hurts everything near the hit
    public float slowAmount = 0f;        // 0.5 = enemy moves at half speed
    public float slowTime = 0f;          // how long the slow lasts (seconds)
    public Color color = Color.blue;

    // 3D models from Assets/Resources/Kenney (leave empty to use simple shapes)
    public string[] bodyPieces;          // tower pieces stacked from bottom to top
    public string headModel = "";        // the weapon on top that turns to aim
    public float headModelYaw = 0f;      // turn the weapon if it points the wrong way (try 180)
    public string ammoModel = "";        // what the tower shoots
    public float ammoSize = 0.45f;
    public float ammoYaw = 0f;           // turn the ammo if arrows fly sideways (try 90 or 180)
}

// ---------- Enemy settings ----------
[System.Serializable]
public class EnemyType
{
    public string name = "Enemy";
    public string waveLetter = "M";      // letter we use in the waves list
    public string info = "";             // short text for the help box
    public float speed = 3f;             // units per second
    public int hp = 5;
    public float armor = 0f;             // blocks this much damage from every hit
    public int reward = 5;               // gold you get for killing it
    public float slowResist = 0f;        // 0 = Frost works fully, 1 = Frost does nothing
    public float healPerSecond = 0f;     // more than 0 = heals enemies around it
    public float healRadius = 0f;
    public string splitInto = "";        // letter of the enemy it splits into when it dies
    public int splitCount = 0;
    public float size = 1f;
    public bool boxShape = false;        // true = cube, false = capsule
    public Color color = Color.red;
    public string model = "";            // 3D model from Assets/Resources/Kenney (empty = simple shape)
}

// This script runs the whole game.
// Just put it on ONE empty GameObject in an empty scene and press Play.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Towers")]
    public TowerType[] towerList =
    {
        new TowerType { name = "Cannon", info = "all-rounder",              cost = 50,  height = 2.5f, fireCooldown = 1.0f,  projectileSpeed = 16f, damage = 3, range = 13f, color = new Color(0.25f, 0.5f, 1f),
                        bodyPieces = new[] { "tower-round-bottom-a", "tower-round-middle-a", "tower-round-top-a" },
                        headModel = "weapon-cannon", ammoModel = "weapon-ammo-cannonball", ammoSize = 0.5f },
        new TowerType { name = "Rapid",  info = "fast, weak vs armor",      cost = 40,  height = 1.5f, fireCooldown = 0.25f, projectileSpeed = 13f, damage = 1, range = 9f,  color = new Color(1f, 0.8f, 0.2f),
                        bodyPieces = new[] { "tower-square-bottom-a", "tower-square-top-a" },
                        headModel = "weapon-turret", ammoModel = "weapon-ammo-bullet", ammoSize = 0.35f },
        new TowerType { name = "Sniper", info = "huge range, beats armor",  cost = 90,  height = 6f,   fireCooldown = 2.2f,  projectileSpeed = 32f, damage = 8, range = 24f, color = new Color(0.7f, 0.3f, 1f),
                        bodyPieces = new[] { "tower-round-bottom-b", "tower-round-middle-b", "tower-round-middle-b", "tower-round-middle-c", "tower-round-top-b" },
                        headModel = "weapon-ballista", ammoModel = "weapon-ammo-arrow", ammoSize = 0.9f },
        new TowerType { name = "Frost",  info = "slows enemies 50%",        cost = 60,  height = 2f,   fireCooldown = 0.8f,  projectileSpeed = 15f, damage = 1, range = 11f, slowAmount = 0.5f, slowTime = 2.5f, color = new Color(0.4f, 0.95f, 1f),
                        bodyPieces = new[] { "tower-round-bottom-c", "tower-round-crystals" },
                        headModel = "detail-crystal", ammoModel = "", ammoSize = 0.45f },
        new TowerType { name = "Mortar", info = "high lob, splash damage",  cost = 110, height = 3f,   fireCooldown = 3.0f,  projectileSpeed = 18f, damage = 5, range = 20f, highArc = true, splashRadius = 3.5f, color = new Color(1f, 0.45f, 0.2f),
                        bodyPieces = new[] { "tower-square-bottom-b", "tower-square-middle-b", "tower-square-top-b" },
                        headModel = "weapon-catapult", ammoModel = "weapon-ammo-boulder", ammoSize = 0.75f },
    };
    public int startingGold = 150;
    public int maxTowers = 10;            // the most towers you can have at once

    [Header("Enemies")]
    public EnemyType[] enemyList =
    {
        new EnemyType { name = "Scout",    waveLetter = "S", info = "fast",                   speed = 5f,   hp = 4,   reward = 4,  size = 0.7f, color = new Color(1f, 0.9f, 0.1f),   model = "enemy-ufo-a" },
        new EnemyType { name = "Soldier",  waveLetter = "M", info = "normal",                 speed = 3.5f, hp = 8,   reward = 5,  size = 1.0f, color = new Color(0.9f, 0.2f, 0.2f),   model = "enemy-ufo-b" },
        new EnemyType { name = "Runner",   waveLetter = "R", info = "VERY fast",              speed = 8f,   hp = 3,   reward = 5,  size = 0.6f, color = new Color(1f, 0.5f, 0.1f),   model = "enemy-ufo-c" },
        new EnemyType { name = "Tank",     waveLetter = "T", info = "slow, armor 2",          speed = 2.2f, hp = 24,  armor = 2f, reward = 12, size = 1.6f, boxShape = true, color = new Color(0.45f, 0.45f, 0.55f), model = "enemy-ufo-d" },
        new EnemyType { name = "Healer",   waveLetter = "H", info = "heals enemies near it",  speed = 3f,   hp = 12,  reward = 12, healPerSecond = 3f, healRadius = 4.5f, size = 1.0f, color = new Color(0.2f, 0.9f, 0.4f), model = "enemy-ufo-b" },
        new EnemyType { name = "Splitter", waveLetter = "X", info = "splits into 3 Scouts",   speed = 3f,   hp = 14,  reward = 8,  splitInto = "S", splitCount = 3, size = 1.3f, boxShape = true, color = new Color(0.85f, 0.3f, 0.9f), model = "enemy-ufo-a-weapon" },
        new EnemyType { name = "BOSS",     waveLetter = "B", info = "armor 3, resists Frost", speed = 1.6f, hp = 160, armor = 3f, reward = 80, slowResist = 0.6f, size = 2.6f, boxShape = true, color = new Color(0.6f, 0.1f, 0.15f), model = "enemy-ufo-d-weapon" },
    };

    // Each string is one wave. Each letter is one enemy.
    public string[] waveList =
    {
        "MMMMMM",
        "SSMMSSMMSS",
        "MMRRMMRRTM",
        "TMMTMMHMM",
        "XXMMXXMMB",
        "RRRRRRSSSSTTH",
        "XXXXHHTTMMMM",
        "TTHTTHRRRRRRXX",
        "RRSSRRSSXXXXHHTTTT",
        "HTTXXRRRRBHXXTTB",
    };
    public string[] waveNames =
    {
        "Warm up", "Scouts", "Runners! They are VERY fast", "Armored Tanks and a Healer", "Splitters and the first BOSS",
        "Speed rush", "Healers keep them alive", "Heavy armor", "Everything at once", "FINAL WAVE: two Bosses",
    };
    public float secondsBetweenSpawns = 0.9f;
    public float hpGrowthPerWave = 0.1f;      // every wave, enemies get 10% more HP
    public float secondsBetweenWaves = 12f;   // next wave starts by itself after this
    public int earlyCallGoldPerSecond = 2;    // bonus gold for calling a wave early

    [Header("Map")]
    // Enemies walk from the first point to the last point. It zig-zags, so it's not a straight line.
    public Vector3[] pathPoints =
    {
        new Vector3(-24, 0, -12), new Vector3(-10, 0, -12), new Vector3(-10, 0, 8),
        new Vector3(2, 0, 8),     new Vector3(2, 0, -6),    new Vector3(14, 0, -6),
        new Vector3(14, 0, 12),   new Vector3(24, 0, 12),
    };
    public Vector2 mapSize = new Vector2(50, 34);
    public float minDistanceFromPath = 2.2f;
    public float minDistanceBetweenTowers = 2.2f;

    [Header("Aiming")]
    public bool usePrediction = true;    // true = aim where the enemy WILL be (press P in game to switch)

    // ---------- game state ----------
    public bool IsGameOver { get; private set; }
    bool playerWon;
    int gold;
    int nextWave;          // index of the next wave to send
    int currentWave = -1;  // index of the wave that is running now
    bool waveRunning;
    bool spawning;
    float countdown = -1f; // seconds until the next wave starts by itself (-1 = wait for SPACE)
    int kills;
    int buildType;
    Tower selectedTower;
    Tower hoveredTower;
    string placeProblem;
    string bannerText;
    float bannerTimer;
    float gameSpeed = 1f;
    bool showHelp = true;      // H hides / shows the big help text
    float camYaw = 0f;         // camera turn around the map (Q / E)
    float camDistance = 40f;   // camera zoom (mouse scroll)

    Camera cam;
    GameObject ghost;
    Renderer[] ghostRenderers;
    LineRenderer selectionRing;
    readonly List<Tower> towers = new List<Tower>();
    readonly List<Rect> uiRects = new List<Rect>();

    GUIStyle textStyle, bigStyle, smallStyle;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        SetupCamera();
        BuildMap();

        selectionRing = MakeRing(null, new Color(1f, 0.85f, 0.2f), 5f, 0.08f);
        if (selectionRing != null) selectionRing.gameObject.SetActive(false);

        ResetGame();
    }

    // ================= INPUT + MAIN LOOP =================

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.rKey.wasPressedThisFrame) ResetGame();
            if (kb.pKey.wasPressedThisFrame) usePrediction = !usePrediction;
            if (kb.spaceKey.wasPressedThisFrame) CallNextWave();
            if (kb.fKey.wasPressedThisFrame) ToggleSpeed();
            if (kb.digit1Key.wasPressedThisFrame) SelectBuildType(0);
            if (kb.digit2Key.wasPressedThisFrame) SelectBuildType(1);
            if (kb.digit3Key.wasPressedThisFrame) SelectBuildType(2);
            if (kb.digit4Key.wasPressedThisFrame) SelectBuildType(3);
            if (kb.digit5Key.wasPressedThisFrame) SelectBuildType(4);
            if (kb.uKey.wasPressedThisFrame) UpgradeSelected();
            if (kb.xKey.wasPressedThisFrame) SellSelected();
            if (kb.escapeKey.wasPressedThisFrame) SelectTower(null);
            if (kb.hKey.wasPressedThisFrame) showHelp = !showHelp;

            // Q and E turn the camera around the map (like the prof's project)
            if (kb.qKey.isPressed) camYaw -= 60f * Time.unscaledDeltaTime;
            if (kb.eKey.isPressed) camYaw += 60f * Time.unscaledDeltaTime;

            // + and - keys zoom too (for people without a scroll wheel)
            if (kb.equalsKey.isPressed) camDistance -= 25f * Time.unscaledDeltaTime;
            if (kb.minusKey.isPressed) camDistance += 25f * Time.unscaledDeltaTime;
        }

        // mouse wheel / trackpad scroll = zoom in and out
        if (Mouse.current != null)
        {
            // different Macs / mice send very different numbers, so we cap it
            float scroll = Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -3f, 3f);
            camDistance -= scroll * 1.2f;
        }
        UpdateCamera();

        if (bannerTimer > 0f) bannerTimer -= Time.unscaledDeltaTime;

        UpdateWaveTimer();
        CheckIfWaveIsDone();
        UpdateMouse();

        // keep the yellow ring on the selected tower
        if (selectionRing != null)
        {
            bool show = selectedTower != null && !IsGameOver;
            selectionRing.gameObject.SetActive(show);
            if (show)
            {
                selectionRing.transform.position = selectedTower.transform.position + Vector3.up * 0.08f;
                SetRingRadius(selectionRing, selectedTower.Range);
            }
        }
    }

    void ToggleSpeed()
    {
        gameSpeed = gameSpeed == 1f ? 2f : 1f;
        if (!IsGameOver) Time.timeScale = gameSpeed;
    }

    void SelectBuildType(int index)
    {
        if (index < 0 || index >= towerList.Length) return;
        buildType = index;
        SelectTower(null);
        MakeGhost();
    }

    void SelectTower(Tower t)
    {
        selectedTower = t;
    }

    void UpgradeSelected()
    {
        if (selectedTower == null || IsGameOver) return;
        if (selectedTower.Level >= Tower.MaxLevel) { ShowBanner("Already max level", 1.5f); return; }
        int cost = selectedTower.UpgradeCost;
        if (gold < cost) { ShowBanner("Not enough gold to upgrade", 1.5f); return; }
        gold -= cost;
        selectedTower.Upgrade();
    }

    void SellSelected()
    {
        if (selectedTower == null || IsGameOver) return;
        gold += selectedTower.SellValue;
        towers.Remove(selectedTower);
        HitEffect.Spawn(selectedTower.transform.position + Vector3.up, Color.white, 2f);
        Destroy(selectedTower.gameObject);
        selectedTower = null;
    }

    // ================= MOUSE: PLACE OR SELECT TOWERS =================

    void UpdateMouse()
    {
        placeProblem = null;
        hoveredTower = null;
        Mouse mouse = Mouse.current;
        if (ghost == null) return;
        if (IsGameOver || mouse == null)
        {
            ghost.SetActive(false);
            return;
        }

        Vector2 mousePos = mouse.position.ReadValue();

        // don't do anything when the mouse is on top of a text box
        float s = Screen.height / 900f;
        Vector2 guiPos = new Vector2(mousePos.x / s, (Screen.height - mousePos.y) / s);
        foreach (Rect r in uiRects)
        {
            if (r.Contains(guiPos))
            {
                ghost.SetActive(false);
                return;
            }
        }

        // shoot a ray from the camera to the flat ground (y = 0)
        Ray ray = cam.ScreenPointToRay(mousePos);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
        if (!groundPlane.Raycast(ray, out float dist))
        {
            ghost.SetActive(false);
            return;
        }
        Vector3 spot = ray.GetPoint(dist);
        spot.y = 0f;

        // mouse is off the grass: hide the preview (and its range circle)
        if (Mathf.Abs(spot.x) > mapSize.x / 2f || Mathf.Abs(spot.z) > mapSize.y / 2f)
        {
            ghost.SetActive(false);
            return;
        }
        bool clicked = mouse.leftButton.wasPressedThisFrame;

        if (mouse.rightButton.wasPressedThisFrame) SelectTower(null);

        // is the mouse on top of a tower? then clicking selects it
        hoveredTower = FindTowerNear(spot, 1.4f);
        if (hoveredTower != null)
        {
            ghost.SetActive(false);
            if (clicked) SelectTower(hoveredTower);
            return;
        }

        // a tower is selected: clicking on empty grass just un-selects it
        if (selectedTower != null)
        {
            ghost.SetActive(false);
            if (clicked) SelectTower(null);
            return;
        }

        // build mode
        placeProblem = CheckSpot(spot);
        bool ok = placeProblem == null;

        ghost.SetActive(true);
        ghost.transform.position = spot;
        Color c = ok ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.25f, 0.25f);
        foreach (Renderer r in ghostRenderers) r.material.color = c;

        if (ok && clicked) PlaceTower(spot);
    }

    Tower FindTowerNear(Vector3 p, float maxDist)
    {
        Tower best = null;
        float bestDist = maxDist;
        foreach (Tower t in towers)
        {
            if (t == null) continue;
            Vector3 d = t.transform.position - p;
            d.y = 0f;
            if (d.magnitude < bestDist)
            {
                best = t;
                bestDist = d.magnitude;
            }
        }
        return best;
    }

    // returns null if the spot is OK, or a short reason if it's not
    string CheckSpot(Vector3 p)
    {
        if (towers.Count >= maxTowers) return "tower limit reached (" + maxTowers + ")";
        if (gold < towerList[buildType].cost) return "not enough gold";
        if (Mathf.Abs(p.x) > mapSize.x / 2f - 1f || Mathf.Abs(p.z) > mapSize.y / 2f - 1f) return "outside the map";

        for (int i = 0; i < pathPoints.Length - 1; i++)
        {
            if (DistanceToSegmentXZ(p, pathPoints[i], pathPoints[i + 1]) < minDistanceFromPath)
                return "too close to the road";
        }

        foreach (Tower t in towers)
        {
            Vector3 d = t.transform.position - p;
            d.y = 0f;
            if (d.magnitude < minDistanceBetweenTowers) return "too close to another tower";
        }
        return null;
    }

    void PlaceTower(Vector3 spot)
    {
        TowerType type = towerList[buildType];
        GameObject go = BuildTowerVisual(type, out Transform head, out bool headIsModel);
        go.name = type.name + " Tower";
        go.transform.position = spot;

        Tower tower = go.AddComponent<Tower>();
        tower.Setup(type, head, headIsModel);

        towers.Add(tower);
        gold -= type.cost;
        HitEffect.Spawn(spot + Vector3.up * 0.5f, type.color, 2f);
    }

    // Makes the tower body + the turning head on top.
    // Used for the real tower AND the "ghost" preview.
    // headIsModel = true if the head is a Kenney weapon (it only turns left/right, it doesn't tilt)
    GameObject BuildTowerVisual(TowerType t, out Transform head, out bool headIsModel)
    {
        GameObject root = new GameObject(t.name); // made at (0,0,0), we move it after

        // ---- body: stack the Kenney pieces, or use a simple cylinder ----
        if (!BuildModelStack(t, root.transform))
        {
            // Unity's cylinder is 2 units tall, so we use height / 2
            GameObject body = MakeShape(PrimitiveType.Cylinder, root.transform, t.color);
            body.transform.localScale = new Vector3(1.4f, t.height / 2f, 1.4f);
            body.transform.localPosition = new Vector3(0f, t.height / 2f, 0f);

            // a wider base so towers look more solid
            GameObject foot = MakeShape(PrimitiveType.Cylinder, root.transform, Darker(t.color));
            foot.transform.localScale = new Vector3(2f, 0.15f, 2f);
            foot.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        }

        // ---- head: the part that turns to aim ----
        // "Head" is an empty holder sitting on top of the tower. The weapon goes inside it.
        GameObject h = new GameObject("Head");
        h.transform.SetParent(root.transform, false);
        h.transform.localPosition = new Vector3(0f, t.height + 0.4f, 0f);
        head = h.transform;

        GameObject weapon = PlaceModel(t.headModel, head, 1.4f, -0.4f, t.headModelYaw);
        headIsModel = weapon != null;
        if (weapon == null)
        {
            GameObject cube = MakeShape(t.splashRadius > 0f ? PrimitiveType.Sphere : PrimitiveType.Cube, head, Darker(t.color));
            cube.transform.localScale = t.splashRadius > 0f ? new Vector3(1.1f, 1.1f, 1.1f) : new Vector3(0.6f, 0.6f, 1.4f);
        }

        return root;
    }

    // Stacks the tower pieces (bottom, middle, top) on top of each other,
    // then stretches the stack so it is exactly t.height tall.
    // Returns false if there are no pieces or one is missing (then we use simple shapes).
    bool BuildModelStack(TowerType t, Transform root)
    {
        if (t.bodyPieces == null || t.bodyPieces.Length == 0) return false;

        GameObject body = new GameObject("Body");
        body.transform.SetParent(root, false);

        float y = 0f;     // how tall the stack is so far
        float wide = 0f;  // widest piece
        foreach (string piece in t.bodyPieces)
        {
            GameObject prefab = LoadModel(piece);
            if (prefab == null)
            {
                Destroy(body);
                return false;
            }
            GameObject m = Instantiate(prefab, body.transform, false);
            RemoveColliders(m);
            m.transform.localPosition = Vector3.zero;

            // measure the piece, then put its bottom on top of the last piece
            Bounds b = GetBounds(m);
            m.transform.localPosition = new Vector3(-b.center.x, y - b.min.y, -b.center.z);
            y += b.size.y;
            wide = Mathf.Max(wide, b.size.x, b.size.z);
        }

        if (y <= 0f || wide <= 0f)
        {
            Destroy(body);
            return false;
        }

        // make it about 1.8 wide and exactly t.height tall
        float k = 1.8f / wide;
        body.transform.localScale = new Vector3(k, t.height / y, k);
        return true;
    }

    void MakeGhost()
    {
        if (ghost != null) Destroy(ghost);
        TowerType t = towerList[buildType];
        ghost = BuildTowerVisual(t, out _, out _);
        ghost.name = "Ghost (preview)";
        MakeRing(ghost.transform, Color.white, t.range, 0.08f); // shows how far it can shoot
        ghostRenderers = ghost.GetComponentsInChildren<Renderer>();
    }

    // ================= WAVES + ENEMIES =================

    void UpdateWaveTimer()
    {
        if (IsGameOver || waveRunning || countdown < 0f) return;
        countdown -= Time.deltaTime;
        if (countdown <= 0f) StartNextWave();
    }

    // SPACE: send the next wave now. If the timer is running, you get bonus gold for being brave.
    void CallNextWave()
    {
        if (IsGameOver || waveRunning || nextWave >= waveList.Length) return;
        if (countdown > 0f)
        {
            int bonus = Mathf.CeilToInt(countdown) * earlyCallGoldPerSecond;
            gold += bonus;
            ShowBanner("Called early: +" + bonus + " gold", 1.5f);
        }
        StartNextWave();
    }

    void StartNextWave()
    {
        if (nextWave >= waveList.Length) return;
        currentWave = nextWave;
        nextWave++;
        countdown = -1f;
        waveRunning = true;

        string title = currentWave < waveNames.Length ? waveNames[currentWave] : "";
        ShowBanner("WAVE " + (currentWave + 1) + ": " + title, 3f);
        StartCoroutine(SpawnWave(waveList[currentWave]));
    }

    IEnumerator SpawnWave(string wave)
    {
        spawning = true;
        foreach (char letter in wave)
        {
            EnemyType type = FindEnemyType(letter);
            if (type != null)
            {
                SpawnEnemy(type, pathPoints[0], 1, 0f);
                if (type.boxShape && type.size >= 2.5f) ShowBanner("BOSS INCOMING!", 2f);
            }
            yield return new WaitForSeconds(secondsBetweenSpawns);
        }
        spawning = false;
    }

    EnemyType FindEnemyType(char letter)
    {
        foreach (EnemyType t in enemyList)
        {
            if (!string.IsNullOrEmpty(t.waveLetter) && char.ToUpper(t.waveLetter[0]) == char.ToUpper(letter)) return t;
        }
        return null;
    }

    float CurrentHpScale()
    {
        return 1f + hpGrowthPerWave * Mathf.Max(0, currentWave);
    }

    // groundPoint = where on the road it starts, startPoint = which corner it walks to first
    void SpawnEnemy(EnemyType t, Vector3 groundPoint, int startPoint, float traveled)
    {
        // capsule is 2 units tall, cube is 1 unit tall, so the center height is different
        float halfHeight = t.boxShape ? t.size / 2f : t.size;

        GameObject go = new GameObject(t.name);
        go.transform.position = new Vector3(groundPoint.x, halfHeight, groundPoint.z);

        // Kenney UFO model, floating in the middle. We tint it with the enemy's color
        // so you can tell the types apart (the same UFO can be used for 2 types).
        GameObject m = PlaceModel(t.model, go.transform, t.size * 1.5f, float.NaN, 0f);
        if (m != null)
        {
            Color tint = Color.Lerp(Color.white, t.color, 0.6f);
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) r.material.color = tint;
        }
        else
        {
            GameObject shape = MakeShape(t.boxShape ? PrimitiveType.Cube : PrimitiveType.Capsule, go.transform, t.color);
            shape.transform.localScale = Vector3.one * t.size;

            // armored enemies get a gray "helmet" plate on top
            if (t.armor > 0f)
            {
                GameObject plate = MakeShape(PrimitiveType.Cube, go.transform, new Color(0.75f, 0.75f, 0.8f));
                plate.transform.localScale = new Vector3(t.size * 1.05f, t.size * 0.15f, t.size * 1.05f);
                plate.transform.localPosition = new Vector3(0f, halfHeight, 0f);
            }
        }

        // healers show a green circle: everything inside gets healed
        if (t.healPerSecond > 0f) MakeRing(go.transform, new Color(0.2f, 1f, 0.4f), t.healRadius, -halfHeight + 0.08f);

        // physics parts: a trigger collider so the projectiles can hit it,
        // and a kinematic rigidbody so we can move it along the path
        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = Mathf.Max(0.6f, t.size * 0.7f);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        Enemy e = go.AddComponent<Enemy>();
        e.Setup(t, pathPoints, halfHeight, CurrentHpScale(), startPoint, traveled);
    }

    void CheckIfWaveIsDone()
    {
        if (IsGameOver || !waveRunning || spawning || Enemy.All.Count > 0) return;

        waveRunning = false;
        if (nextWave >= waveList.Length)
        {
            EndGame(true);
            return;
        }

        int bonus = 20 + 5 * (currentWave + 1);
        gold += bonus;
        countdown = secondsBetweenWaves;
        ShowBanner("Wave " + (currentWave + 1) + " cleared! +" + bonus + " gold", 2.5f);
    }

    public void OnEnemyKilled(Enemy e)
    {
        kills++;
        gold += e.Type.reward;

        // splitters break into smaller enemies right where they died
        if (e.Type.splitCount > 0 && !string.IsNullOrEmpty(e.Type.splitInto))
        {
            EnemyType child = FindEnemyType(e.Type.splitInto[0]);
            if (child != null)
            {
                Vector3 back = e.Velocity.sqrMagnitude > 0.01f ? -e.Velocity.normalized : Vector3.zero;
                for (int i = 0; i < e.Type.splitCount; i++)
                {
                    Vector3 p = e.Position + back * (i * 0.8f);
                    SpawnEnemy(child, p, e.NextPoint, e.DistanceTraveled - i * 0.8f);
                }
            }
        }
    }

    // called by an enemy when it gets to the end of the path
    public void OnEnemyReachedEnd()
    {
        EndGame(false);
    }

    void EndGame(bool won)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        playerWon = won;
        Time.timeScale = 0f; // freeze everything
        if (ghost != null) ghost.SetActive(false);
    }

    void ResetGame()
    {
        StopAllCoroutines();

        // clean up everything from the last game
        foreach (Enemy e in new List<Enemy>(Enemy.All)) if (e != null) Destroy(e.gameObject);
        Enemy.All.Clear();
        foreach (Projectile p in new List<Projectile>(Projectile.All)) if (p != null) Destroy(p.gameObject);
        Projectile.All.Clear();
        foreach (Tower t in towers) if (t != null) Destroy(t.gameObject);
        towers.Clear();

        gameSpeed = 1f;
        Time.timeScale = 1f;
        IsGameOver = false;
        playerWon = false;
        gold = startingGold;
        nextWave = 0;
        currentWave = -1;
        waveRunning = false;
        spawning = false;
        countdown = -1f;
        kills = 0;
        buildType = 0;
        selectedTower = null;
        bannerTimer = 0f;
        MakeGhost();
    }

    void ShowBanner(string text, float seconds)
    {
        bannerText = text;
        bannerTimer = seconds;
    }

    // ================= MAP + CAMERA =================

    void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
        }

        // light blue sky instead of the gray background
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
        cam.farClipPlane = 500f;
        UpdateCamera();
    }

    // The camera looks down at the middle of the map from an angle.
    // camYaw turns it around the map, camDistance zooms in and out.
    void UpdateCamera()
    {
        if (cam == null) return;
        camDistance = Mathf.Clamp(camDistance, 15f, 65f);
        Vector3 target = new Vector3(0f, 0f, 1f);
        Quaternion angle = Quaternion.Euler(52f, camYaw, 0f); // 52 = how much it looks down
        cam.transform.position = target + angle * new Vector3(0f, 0f, -camDistance);
        cam.transform.LookAt(target);
    }

    void BuildMap()
    {
        GameObject map = new GameObject("Map");

        // big darker grass all around, so the map doesn't float in the air (just for looks, no collider)
        GameObject outer = MakeShape(PrimitiveType.Cube, map.transform, new Color(0.24f, 0.45f, 0.22f));
        outer.name = "Outer Grass";
        outer.transform.localScale = new Vector3(400f, 0.2f, 400f);
        outer.transform.position = new Vector3(0f, -0.35f, 0f);

        // the ground. Projectiles look for the name "Ground", so don't rename it
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.SetParent(map.transform);
        ground.transform.localScale = new Vector3(mapSize.x, 0.2f, mapSize.y);
        ground.transform.position = new Vector3(0f, -0.1f, 0f);
        ground.GetComponent<Renderer>().material.color = new Color(0.35f, 0.6f, 0.3f);

        // the dirt road that enemies follow
        Color roadColor = new Color(0.75f, 0.6f, 0.4f);
        for (int i = 0; i < pathPoints.Length - 1; i++)
        {
            Vector3 a = pathPoints[i];
            Vector3 b = pathPoints[i + 1];
            GameObject road = MakeShape(PrimitiveType.Cube, map.transform, roadColor);
            road.name = "Road " + i;
            road.transform.position = (a + b) / 2f + Vector3.up * 0.02f;
            road.transform.rotation = Quaternion.LookRotation(b - a);
            road.transform.localScale = new Vector3(2.4f, 0.05f, Vector3.Distance(a, b) + 2.4f);
        }

        // green circle = start, red circle = end
        GameObject start = MakeShape(PrimitiveType.Cylinder, map.transform, Color.green);
        start.transform.position = pathPoints[0] + Vector3.up * 0.05f;
        start.transform.localScale = new Vector3(3f, 0.05f, 3f);

        // Kenney spawn pad on top of the start, where the UFOs come out
        GameObject spawnHolder = new GameObject("Spawn Pad");
        spawnHolder.transform.SetParent(map.transform, false);
        spawnHolder.transform.position = pathPoints[0];
        PlaceModel("spawn-round", spawnHolder.transform, 2.6f, 0.05f, 0f);

        GameObject end = MakeShape(PrimitiveType.Cylinder, map.transform, Color.red);
        end.transform.position = pathPoints[pathPoints.Length - 1] + Vector3.up * 0.05f;
        end.transform.localScale = new Vector3(3f, 0.05f, 3f);

        // some random rocks and trees so the map isn't empty (they stay away from the road)
        Random.State oldState = Random.state;
        Random.InitState(42); // same "random" map every time
        for (int i = 0; i < 40; i++)
        {
            Vector3 p = new Vector3(Random.Range(-mapSize.x / 2f + 1f, mapSize.x / 2f - 1f), 0f,
                                    Random.Range(-mapSize.y / 2f + 1f, mapSize.y / 2f - 1f));
            bool nearRoad = false;
            for (int k = 0; k < pathPoints.Length - 1; k++)
                if (DistanceToSegmentXZ(p, pathPoints[k], pathPoints[k + 1]) < 3.5f) nearRoad = true;
            if (nearRoad) continue;

            // try a Kenney tree / rock / crystal first
            string[] decoModels = { "detail-tree", "detail-tree-large", "detail-tree", "detail-rocks", "detail-rocks-large", "detail-crystal" };
            string pick = decoModels[Random.Range(0, decoModels.Length)];
            float decoSize = Random.Range(1.4f, 2.4f);
            float decoYaw = Random.Range(0f, 360f);
            GameObject holder = new GameObject("Deco");
            holder.transform.SetParent(map.transform, false);
            holder.transform.position = p;
            if (PlaceModel(pick, holder.transform, decoSize, 0f, decoYaw) != null) continue;
            Destroy(holder);

            // no model? use simple shapes instead
            if (Random.value < 0.5f)
            {
                // tree: brown stick + green ball
                GameObject trunk = MakeShape(PrimitiveType.Cylinder, map.transform, new Color(0.4f, 0.25f, 0.1f));
                trunk.transform.position = p + Vector3.up * 0.6f;
                trunk.transform.localScale = new Vector3(0.3f, 0.6f, 0.3f);
                GameObject leaves = MakeShape(PrimitiveType.Sphere, map.transform, new Color(0.15f, 0.45f, 0.15f));
                leaves.transform.position = p + Vector3.up * 1.6f;
                leaves.transform.localScale = Vector3.one * Random.Range(1.2f, 1.8f);
            }
            else
            {
                // rock: flat gray cube turned a little
                GameObject rock = MakeShape(PrimitiveType.Cube, map.transform, new Color(0.5f, 0.5f, 0.5f));
                rock.transform.position = p + Vector3.up * 0.2f;
                rock.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
                rock.transform.localScale = new Vector3(Random.Range(0.5f, 1f), 0.4f, Random.Range(0.5f, 1f));
            }
        }
        Random.state = oldState;
    }

    // ================= ON SCREEN TEXT =================

    void OnGUI()
    {
        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = true };
            textStyle.normal.textColor = Color.white;
            bigStyle = new GUIStyle(textStyle) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
            smallStyle = new GUIStyle(textStyle) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        }

        // scale the UI so it looks the same on any screen size
        float s = Screen.height / 900f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float screenW = Screen.width / s;
        float screenH = 900f;
        uiRects.Clear();

        DrawHealthBars(s);

        // ---- left box: how to play ----
        DrawPanel(new Rect(10f, 10f, showHelp ? 430f : 330f, 0f), BuildHelpText());

        // ---- right box: gold, wave, timer ----
        DrawPanel(new Rect(screenW - 330f, 10f, 320f, 0f), BuildStatusText());

        // ---- bottom left: the tower you clicked on ----
        if (selectedTower != null && !IsGameOver)
        {
            string info = BuildSelectedText();
            float h = textStyle.CalcHeight(new GUIContent(info), 400f) + 24f;
            DrawPanel(new Rect(10f, screenH - h - 10f, 424f, 0f), info);
        }

        // ---- banner in the top middle ----
        if (bannerTimer > 0f && !IsGameOver && !string.IsNullOrEmpty(bannerText))
        {
            Rect r = new Rect(screenW / 2f - 300f, 20f, 600f, 60f);
            GUI.Box(r, GUIContent.none);
            GUI.Box(r, GUIContent.none);
            GUI.Label(r, "<size=26><b>" + bannerText + "</b></size>", bigStyle);
        }

        // ---- big message in the middle when the game ends ----
        if (IsGameOver)
        {
            string msg = playerWon
                ? "<color=#7CFC00>YOU WIN!</color>\n<size=24>All " + waveList.Length + " waves cleared. Kills: " + kills + ". Press R to play again.</size>"
                : "<color=#FF5050>GAME OVER</color>\n<size=24>An enemy made it to the end on wave " + (currentWave + 1) + ". Press R to try again.</size>";
            Rect r = new Rect(screenW / 2f - 360f, screenH / 2f - 90f, 720f, 180f);
            GUI.Box(r, GUIContent.none);
            GUI.Box(r, GUIContent.none);
            GUI.Label(r, msg, bigStyle);
        }
        else if (!waveRunning && nextWave < waveList.Length)
        {
            string msg = countdown > 0f
                ? "Next wave in <b>" + Mathf.CeilToInt(countdown) + "</b>s. Press <b>SPACE</b> to call it now for +" + Mathf.CeilToInt(countdown) * earlyCallGoldPerSecond + " gold"
                : "Build your towers, then press <b>SPACE</b> to send wave 1";
            Rect r = new Rect(screenW / 2f - 380f, screenH - 70f, 760f, 54f);
            GUI.Box(r, GUIContent.none);
            GUI.Label(r, "<size=22>" + msg + "</size>", bigStyle);
            uiRects.Add(r);
        }
    }

    // draws a dark box that grows to fit the text, and remembers it so clicks don't go through
    void DrawPanel(Rect r, string text)
    {
        float textH = textStyle.CalcHeight(new GUIContent(text), r.width - 24f);
        r.height = textH + 24f;
        GUI.Box(r, GUIContent.none);
        GUI.Box(r, GUIContent.none); // drawn twice so it's darker and easier to read
        GUI.Label(new Rect(r.x + 12f, r.y + 12f, r.width - 24f, textH), text, textStyle);
        uiRects.Add(r);
    }

    void DrawHealthBars(float s)
    {
        if (cam == null) return;
        foreach (Enemy e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.HalfHeight + 0.7f));
            if (sp.z < 0f) continue;

            float w = 30f + e.Type.size * 18f; // bigger enemies get bigger bars
            float x = sp.x / s - w / 2f;
            float y = (Screen.height - sp.y) / s;
            float pct = Mathf.Clamp01(e.Hp / e.MaxHp);

            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(x - 1f, y - 1f, w + 2f, 7f), Texture2D.whiteTexture);
            // green -> yellow -> red as HP goes down. Light blue = slowed by Frost
            GUI.color = e.IsSlowed ? new Color(0.4f, 0.9f, 1f) : Color.Lerp(Color.red, Color.green, pct);
            GUI.DrawTexture(new Rect(x, y, w * pct, 5f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (e.Type.armor > 0f || e.Type.size >= 2.5f)
                GUI.Label(new Rect(x - 20f, y - 16f, w + 40f, 14f), e.Type.name + (e.Type.armor > 0f ? "  [armor " + e.Type.armor + "]" : ""), smallStyle);
        }
    }

    string BuildHelpText()
    {
        StringBuilder sb = new StringBuilder();

        // small version (press H): the "how to place" steps always stay on screen
        if (!showHelp)
        {
            TowerType bt = towerList[buildType];
            sb.AppendLine("<b>HOW TO PLACE:</b> press <b>1</b>-<b>" + towerList.Length + "</b>, then <b>left-click</b> a <color=#7CFC00>green</color> spot");
            sb.AppendLine("Building: <color=#FFD700><b>" + bt.name + "</b> $" + bt.cost + "</color>");
            sb.Append("<b>H</b> = show full help");
            if (placeProblem != null && !IsGameOver && hoveredTower == null && selectedTower == null)
                sb.Append("\n<color=#FF5050>Can't build here: " + placeProblem + "</color>");
            return sb.ToString();
        }

        sb.AppendLine("<b><size=20>TOWER DEFENSE</size></b>");
        sb.AppendLine("<b>HOW TO PLACE A TOWER</b>");
        sb.AppendLine("1. Press <b>1</b> to <b>" + towerList.Length + "</b> to pick a tower");
        sb.AppendLine("2. Move the mouse onto the grass: <color=#7CFC00>green</color> = OK, <color=#FF5050>red</color> = can't build. The circle shows its range");
        sb.AppendLine("3. <b>Left-click</b> to build (costs gold)");
        sb.AppendLine("<b>Click a tower</b> you built: <b>U</b> = upgrade, <b>X</b> = sell");
        sb.AppendLine();

        for (int i = 0; i < towerList.Length; i++)
        {
            TowerType t = towerList[i];
            string line = "[" + (i + 1) + "] <b>" + t.name + "</b> $" + t.cost + ": " + t.info +
                          "\n      every " + t.fireCooldown.ToString("0.0#") + "s, speed " + t.projectileSpeed + ", height " + t.height + ", dmg " + t.damage;
            if (i == buildType && selectedTower == null) sb.AppendLine("<color=#FFD700>> " + line + "</color>");
            else sb.AppendLine("  " + line);
        }
        sb.Append("\n<b>H</b> = hide this help");

        if (placeProblem != null && !IsGameOver && hoveredTower == null && selectedTower == null)
            sb.Append("\n<color=#FF5050>Can't build here: " + placeProblem + "</color>");
        return sb.ToString().TrimEnd();
    }

    string BuildStatusText()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<size=22><color=#FFD700><b>Gold: " + gold + "</b></color></size>");
        sb.AppendLine("Towers: <b>" + towers.Count + " / " + maxTowers + "</b>");
        sb.AppendLine("Wave: <b>" + Mathf.Max(0, currentWave + 1) + " / " + waveList.Length + "</b>    Kills: <b>" + kills + "</b>");
        sb.AppendLine("<color=#FF8080>If ONE enemy gets through, you lose!</color>");
        sb.AppendLine();
        if (showHelp)
        {
            sb.AppendLine("<b>ENEMIES</b>");
            foreach (EnemyType t in enemyList)
            {
                string hex = ColorUtility.ToHtmlStringRGB(t.color);
                sb.AppendLine("<color=#" + hex + ">■</color> " + t.name + ": " + t.info);
            }
            sb.AppendLine();
        }
        sb.AppendLine("Aim: <b>" + (usePrediction ? "PREDICTIVE" : "DIRECT") + "</b> (P)   Speed: <b>" + gameSpeed + "x</b> (F)");
        sb.AppendLine("SPACE = next wave   R = restart");
        sb.Append("Q/E = turn camera   Scroll or +/- = zoom");
        return sb.ToString();
    }

    string BuildSelectedText()
    {
        Tower t = selectedTower;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<b><size=18>" + t.Type.name + "  (level " + t.Level + " / " + Tower.MaxLevel + ")</size></b>");
        sb.AppendLine("Damage " + t.Damage.ToString("0.#") + "   Every " + t.Cooldown.ToString("0.00") + "s   Range " + t.Range.ToString("0.#"));
        if (t.Level < Tower.MaxLevel)
        {
            string col = gold >= t.UpgradeCost ? "#7CFC00" : "#FF5050";
            sb.AppendLine("<b>U</b> = upgrade for <color=" + col + ">$" + t.UpgradeCost + "</color> (+50% damage, faster, more range)");
        }
        else sb.AppendLine("<color=#FFD700>MAX LEVEL</color>");
        sb.Append("<b>X</b> = sell for $" + t.SellValue + "     <b>Esc</b> / right-click = close");
        return sb.ToString();
    }

    // ================= SMALL HELPERS =================

    // makes a Unity shape with NO collider (just for looks)
    public static GameObject MakeShape(PrimitiveType type, Transform parent, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        if (parent != null) go.transform.SetParent(parent, false);
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    // simple see-through material for lines and trails (built into Unity)
    static Material lineMat;
    public static Material LineMaterial
    {
        get
        {
            if (lineMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) lineMat = new Material(sh);
            }
            return lineMat;
        }
    }

    // draws a circle on the ground (used for range and the healer's area)
    public static LineRenderer MakeRing(Transform parent, Color color, float radius, float height)
    {
        if (LineMaterial == null) return null;
        GameObject go = new GameObject("Ring");
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, height, 0f);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.material = LineMaterial;
        lr.widthMultiplier = 0.12f;
        lr.startColor = color;
        lr.endColor = color;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SetRingRadius(lr, radius);
        return lr;
    }

    public static void SetRingRadius(LineRenderer lr, float radius)
    {
        const int points = 64;
        lr.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float a = i * Mathf.PI * 2f / points;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }
    }

    // ---------- 3D model helpers ----------
    // All models live in Assets/Resources/Kenney, so we can load them by file name (no .fbx).
    const string ModelFolder = "Kenney/";
    static readonly HashSet<string> missingModels = new HashSet<string>();

    public static GameObject LoadModel(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;
        GameObject prefab = Resources.Load<GameObject>(ModelFolder + fileName);
        if (prefab == null && missingModels.Add(fileName))
            Debug.LogWarning("Can't find model 'Assets/Resources/" + ModelFolder + fileName + "'. Using a simple shape instead.");
        return prefab;
    }

    // Puts a copy of a Kenney model inside "parent" and sizes it for us:
    //   width   = how wide the model should be (its widest side)
    //   bottomY = the height its bottom should sit at. Use float.NaN to center it instead.
    //   yaw     = turn it left/right (degrees)
    // Note: this works when the parent is not rotated or scaled yet (that's how we use it).
    // Returns null if the model is missing.
    public static GameObject PlaceModel(string fileName, Transform parent, float width, float bottomY, float yaw)
    {
        GameObject prefab = LoadModel(fileName);
        if (prefab == null) return null;

        GameObject m = Instantiate(prefab, parent, false);
        RemoveColliders(m);
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * m.transform.localRotation;

        // measure it at its normal size
        Bounds b = GetBounds(m);
        Vector3 center = b.center - parent.position;
        float minY = b.min.y - parent.position.y;
        float wide = Mathf.Max(b.size.x, b.size.z);
        if (wide <= 0.0001f) wide = 1f;

        // scale it, then move it so it's centered (and standing on bottomY)
        float k = width / wide;
        m.transform.localScale = m.transform.localScale * k;
        float y = float.IsNaN(bottomY) ? -center.y * k : bottomY - minY * k;
        m.transform.localPosition = new Vector3(-center.x * k, y, -center.z * k);
        return m;
    }

    // a box around every visible part of an object (in world space)
    static Bounds GetBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static void RemoveColliders(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);
    }

    static Color Darker(Color c)
    {
        return new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 1f);
    }

    static float DistanceToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 P = new Vector2(p.x, p.z), A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z);
        Vector2 ab = B - A;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(P - A, ab) / ab.sqrMagnitude) : 0f;
        return Vector2.Distance(P, A + ab * t);
    }
}
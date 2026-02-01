using UnityEngine;
using System.Collections.Generic;

public class MiniCS : MonoBehaviour
{
    // --- OYUN AYARLARI ---
    [Header("Ayarlar")]
    public int botCount = 5;
    public float mapSize = 60f;

    // --- DEĞİŞKENLER ---
    private GameObject player;
    private CharacterController playerController;
    private Camera playerCamera;
    private float xRotation = 0f;
    
    // Ekonomi ve Silah
    private int money = 800;
    private int currentAmmo = 12;
    private int totalAmmo = 24;
    private string currentWeapon = "Glock"; // Glock, AK47, AWP
    private float nextFireTime = 0f;

    // Bot Listesi
    private List<GameObject> bots = new List<GameObject>();

    // --- BAŞLANGIÇ (SETUP) ---
    void Start()
    {
        // 1. Haritayı Oluştur (Procedural Low Poly Map)
        GenerateMap();

        // 2. Oyuncuyu Oluştur
        CreatePlayer();

        // 3. Botları Oluştur
        for (int i = 0; i < botCount; i++) SpawnBot();

        // 4. Mouse'u kilitle
        Cursor.lockState = CursorLockMode.Locked;
    }

    // --- OYUN DÖNGÜSÜ ---
    void Update()
    {
        if (player == null) return;

        HandleMovement();
        HandleShooting();
        HandleInteraction(); // Market vs.
        UpdateBots();
    }

    // --- UI (Ekrana Basit Yazı Yazma) ---
    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 24;
        style.normal.textColor = Color.white;
        style.fontStyle = FontStyle.Bold;

        // Sol Üst Bilgiler
        GUI.Label(new Rect(20, 20, 400, 50), $"CAN: 100 | PARA: ${money}");
        GUI.Label(new Rect(20, 60, 400, 50), $"SİLAH: {currentWeapon} | MERMİ: {currentAmmo}/{totalAmmo}");
        
        // Alt Bilgi (Market)
        GUI.Label(new Rect(20, Screen.height - 60, 600, 50), "MARKET [B] : AK47 ($2700) | AWP ($4750) | R (Şarjör)");
        
        // Nişangah (Crosshair)
        float crossSize = (currentWeapon == "AWP") ? 2 : 6; 
        GUI.Box(new Rect(Screen.width / 2 - crossSize/2, Screen.height / 2 - crossSize/2, crossSize, crossSize), "");
    }

    // --- 1. HAREKET SİSTEMİ ---
    void HandleMovement()
    {
        float speed = (currentWeapon == "AWP") ? 4f : 8f; 
        float mouseSens = 2f;

        // Mouse Bakış
        float mouseX = Input.GetAxis("Mouse X") * mouseSens;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSens;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        player.transform.Rotate(Vector3.up * mouseX);

        // Klavye Hareket
        float x = Input.GetAxis("Horizontal"); // A-D
        float z = Input.GetAxis("Vertical");   // W-S

        Vector3 move = player.transform.right * x + player.transform.forward * z;
        
        if (!playerController.isGrounded) move.y -= 9.8f * Time.deltaTime; // Yerçekimi

        playerController.Move(move * speed * Time.deltaTime);
    }

    // --- 2. SİLAH VE ATEŞ SİSTEMİ ---
    void HandleShooting()
    {
        if (Input.GetButton("Fire1") && Time.time > nextFireTime && currentAmmo > 0)
        {
            float fireRate = (currentWeapon == "Glock") ? 0.2f : (currentWeapon == "AK47") ? 0.1f : 1.5f;
            nextFireTime = Time.time + fireRate;
            currentAmmo--;

            // Raycast (Işın yollama)
            RaycastHit hit;
            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out hit, 100f))
            {
                if (hit.transform.CompareTag("Enemy"))
                {
                    Debug.Log("Düşman Vuruldu!");
                    Destroy(hit.transform.gameObject); // Botu yok et
                    bots.Remove(hit.transform.gameObject);
                    money += 300; // Kill ödülü
                    SpawnBot(); // Yeni bot gelsin (Respawn)
                }
            }
        }

        // Reload
        if (Input.GetKeyDown(KeyCode.R)) currentAmmo = (currentWeapon == "Glock") ? 12 : (currentWeapon == "AWP") ? 10 : 30;
    }

    // --- 3. EKONOMİ VE MARKET ---
    void HandleInteraction()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            if (money >= 4750) { 
                money -= 4750; currentWeapon = "AWP"; totalAmmo = 10; currentAmmo = 10; 
            }
            else if (money >= 2700) { 
                money -= 2700; currentWeapon = "AK47"; totalAmmo = 90; currentAmmo = 30; 
            }
        }
    }

    // --- 4. BOT YAPAY ZEKASI ---
    void UpdateBots()
    {
        for (int i = bots.Count - 1; i >= 0; i--)
        {
            if (bots[i] != null)
            {
                // Oyuncuya dön
                bots[i].transform.LookAt(player.transform);
                // Oyuncuya doğru yürü
                bots[i].transform.position = Vector3.MoveTowards(bots[i].transform.position, player.transform.position, 3.5f * Time.deltaTime);
            }
            else
            {
                bots.RemoveAt(i);
            }
        }
    }

    // --- YARDIMCI FONKSİYONLAR ---
    void CreatePlayer()
    {
        player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0, 2, 0);
        
        playerController = player.AddComponent<CharacterController>();
        playerController.minMoveDistance = 0f;
        
        GameObject camObj = new GameObject("FPSCamera");
        camObj.transform.parent = player.transform;
        camObj.transform.localPosition = new Vector3(0, 0.6f, 0);
        playerCamera = camObj.AddComponent<Camera>();
        
        player.GetComponent<MeshRenderer>().enabled = false; 
    }

    void SpawnBot()
    {
        GameObject bot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bot.name = "Terrorist";
        bot.tag = "Enemy";
        bot.GetComponent<Renderer>().material.color = Color.red; 
        
        float x = Random.Range(-mapSize/2 + 2, mapSize/2 - 2);
        float z = Random.Range(-mapSize/2 + 2, mapSize/2 - 2);
        bot.transform.position = new Vector3(x, 1.1f, z);
        
        bots.Add(bot);
    }

    void GenerateMap()
    {
        // Zemin (Dust 2 Rengi)
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.localScale = new Vector3(mapSize/10, 1, mapSize/10);
        floor.GetComponent<Renderer>().material.color = new Color(0.85f, 0.8f, 0.7f);

        // Duvarlar (Procedural)
        for (int i = 0; i < 25; i++)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall_" + i;
            wall.GetComponent<Renderer>().material.color = new Color(0.8f, 0.7f, 0.5f); // Kum taşı rengi

            float w = Random.Range(3f, 9f);
            float h = Random.Range(2.5f, 5f);
            wall.transform.localScale = new Vector3(w, h, 1f);

            float xPos = Random.Range(-mapSize / 2, mapSize / 2);
            float zPos = Random.Range(-mapSize / 2, mapSize / 2);
            
            // Oyuncunun başladığı merkeze duvar koyma
            if(Vector3.Distance(new Vector3(xPos, 0, zPos), Vector3.zero) < 5f) continue;

            wall.transform.position = new Vector3(xPos, h / 2, zPos);
            
            if (Random.value > 0.5f) wall.transform.Rotate(0, 90, 0);
        }

        // Kutular (Cover)
        for (int j = 0; j < 12; j++)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Crate_" + j;
            box.GetComponent<Renderer>().material.color = new Color(0.4f, 0.25f, 0.1f); // Ahşap rengi
            box.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            
            float xPos = Random.Range(-mapSize / 2, mapSize / 2);
            float zPos = Random.Range(-mapSize / 2, mapSize / 2);
            
             if(Vector3.Distance(new Vector3(xPos, 0, zPos), Vector3.zero) < 5f) continue;

            box.transform.position = new Vector3(xPos, 0.75f, zPos);
        }
    }
}

using UnityEngine;
using Unity.Networking.Transport;
using Unity.Collections;
using System.Globalization;
using System.Text;
using TMPro;

public class GestorXarxa : MonoBehaviour
{
    public static GestorXarxa Instance;
    public ushort port = 5701;

    NetworkDriver driver;
    NetworkConnection conexio;
    public bool esServidor = false; 
    bool estaConnectat = false;

    [Header("Interfície (UI)")]
    public GameObject botoHost;
    public GameObject botoClient;
    public TMP_InputField inputIP;

    [Header("Jugador")]
    public GameObject prefabJugador;
    private GameObject jugadorRival;
    private ScriptPersonaje meuPersonatge;
    
    private Vector3 posDestiRival;

    [Header("Xarxa")]
    [Tooltip("Segons entre enviaments d'estat (0.05 = 20 cops per segon)")]
    public float intervalEnviament = 0.05f;
    private float properEnviament = 0f;

    // Els números sempre viatgen amb punt decimal, sigui quin sigui l'idioma del sistema
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static string F(float v) => v.ToString("0.###", Inv);
    static float P(string s) => float.Parse(s, NumberStyles.Float, Inv);

    void Awake() 
    { 
        Instance = this; 
    }

    void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    public void IniciarHost()
    {
        if (driver.IsCreated) driver.Dispose();
        driver = NetworkDriver.Create();
        var endpoint = NetworkEndpoint.AnyIpv4.WithPort(port);
        
        if (driver.Bind(endpoint) != 0) 
        {
            Debug.LogError("Error: Port ocupat.");
        }
        else 
        { 
            driver.Listen(); 
            esServidor = true; 
            InstanciarMeuJugador(); 
            Debug.Log("Servidor Obert!");
            AmagarBotons(); 
        }
    }

    public void IniciarClient()
    {
        string ipNeta = inputIP.text.Replace("\u200B", "").Trim();
        if (string.IsNullOrEmpty(ipNeta)) return;

        if (!NetworkEndpoint.TryParse(ipNeta, port, out NetworkEndpoint endpoint))
        {
            Debug.LogWarning("Adreça IP no vàlida: " + ipNeta);
            return;
        }

        if (driver.IsCreated) driver.Dispose();
        driver = NetworkDriver.Create();
        conexio = driver.Connect(endpoint);
        esServidor = false;
        
        Debug.Log("Intentant connectar a: " + ipNeta);
    }

    void AmagarBotons() 
    {
        if (botoHost != null) botoHost.SetActive(false); 
        if (botoClient != null) botoClient.SetActive(false); 
        if (inputIP != null) inputIP.gameObject.SetActive(false);
    }

    void ActivarMundo() 
    {
        MonedasManager mm = FindObjectOfType<MonedasManager>();
        if (mm != null) mm.Activar();
        
        GeneradorEnemigo ge = FindObjectOfType<GeneradorEnemigo>();
        if (ge != null) ge.Activar();
        
        DragonFly[] dragons = FindObjectsOfType<DragonFly>();
        foreach(DragonFly d in dragons) 
        {
            d.activo = true;
        }
    }

    void Update()
    {
        if (!driver.IsCreated) return;
        driver.ScheduleUpdate().Complete();

        if (esServidor)
        {
            NetworkConnection c;
            while ((c = driver.Accept()) != default(NetworkConnection)) 
            { 
                conexio = c; 
                estaConnectat = true; 
                Debug.Log("RIVAL CONNECTAT!");
                ActivarMundo(); 
            }
        }

        NetworkEvent.Type cmd;
        while ((cmd = driver.PopEvent(out NetworkConnection con, out DataStreamReader stream)) != NetworkEvent.Type.Empty)
        {
            if (cmd == NetworkEvent.Type.Connect) 
            {
                estaConnectat = true;
                Debug.Log("Connectat amb èxit!");
                if (!esServidor) 
                { 
                    InstanciarMeuJugador(); 
                    AmagarBotons(); 
                    ActivarMundo(); 
                }
            }
            else if (cmd == NetworkEvent.Type.Data) 
            {
                NativeArray<byte> rawData = new NativeArray<byte>(stream.Length, Allocator.Temp);
                stream.ReadBytes(rawData);
                string msg = Encoding.UTF8.GetString(rawData.ToArray());
                rawData.Dispose();
                ProcessarMissatgeSegur(msg);
            }
            else if (cmd == NetworkEvent.Type.Disconnect)
            {
                estaConnectat = false;
                Debug.Log("S'ha perdut la connexió.");
            }
        }

        if (estaConnectat && conexio != default(NetworkConnection) && meuPersonatge != null && Time.unscaledTime >= properEnviament)
        {
            properEnviament = Time.unscaledTime + intervalEnviament;

            Animator anim = meuPersonatge.GetComponent<Animator>();
            Vector3 p = meuPersonatge.transform.position;
            string dadesJugador = "POS|" + F(p.x) + "|" + F(p.y) + "|" + 
                                  meuPersonatge.GetComponent<SpriteRenderer>().flipX + "|" +
                                  F(anim.GetFloat("Speed")) + "|" + anim.GetBool("Grounded");
            EnviarDades(dadesJugador);

            if (esServidor) 
            {
                Enemigo e = FindObjectOfType<Enemigo>();
                if (e != null) 
                {
                    bool flipE = e.GetComponent<SpriteRenderer>().flipX;
                    EnviarDades("ENEM|" + F(e.transform.position.x) + "|" + F(e.transform.position.y) + "|" + flipE);
                }
                
                DragonFly[] dragons = FindObjectsOfType<DragonFly>();
                if (dragons.Length > 0) 
                {
                    string msgDracs = "DRAGS";
                    foreach(DragonFly d in dragons) 
                    {
                        msgDracs += "|" + F(d.transform.position.x) + "|" + F(d.transform.position.y) + "|" + F(d.transform.localScale.x);
                    }
                    EnviarDades(msgDracs);
                }
            }
        }

        if (jugadorRival != null)
        {
            jugadorRival.transform.position = Vector3.Lerp(jugadorRival.transform.position, posDestiRival, Time.deltaTime * 15f);
        }
    }

    void InstanciarMeuJugador() 
    {
        GameObject obj = Instantiate(prefabJugador, new Vector3(-5, 0, 0), Quaternion.identity);
        meuPersonatge = obj.GetComponent<ScriptPersonaje>();
        meuPersonatge.esLocal = true;
        obj.GetComponent<SpriteRenderer>().sortingOrder = 10;
    }

    public void EnviarDades(string msg) 
    {
        if (!driver.IsCreated || conexio == default(NetworkConnection)) return;
        
        driver.BeginSend(conexio, out var writer);
        NativeArray<byte> rawData = new NativeArray<byte>(Encoding.UTF8.GetBytes(msg), Allocator.Temp);
        writer.WriteBytes(rawData);
        driver.EndSend(writer);
        rawData.Dispose();
    }

    // Un missatge mal format no ha de tombar el joc: l'ignorem i ho registrem
    void ProcessarMissatgeSegur(string msg)
    {
        try
        {
            ProcessarMissatge(msg);
        }
        catch (System.Exception ex) when (ex is System.FormatException || ex is System.IndexOutOfRangeException)
        {
            Debug.LogWarning("Missatge de xarxa ignorat (" + ex.GetType().Name + "): " + msg);
        }
    }

    void ProcessarMissatge(string msg) 
    {
        string[] d = msg.Split('|');
        
        if (d[0] == "POS") 
        {
            if (jugadorRival == null) CrearRival();
            
            posDestiRival = new Vector3(P(d[1]), P(d[2]), 0);
            jugadorRival.GetComponent<SpriteRenderer>().flipX = bool.Parse(d[3]);
            
            Animator a = jugadorRival.GetComponent<Animator>();
            if (a != null) 
            { 
                a.SetFloat("Speed", P(d[4])); 
                a.SetBool("Grounded", bool.Parse(d[5])); 
            }
        }
        else if (d[0] == "HIT") 
        {
            if (jugadorRival != null) StartCoroutine(ParpellejarRival());
        }
        else if (d[0] == "RIVAL_MORT") 
        {
            if (jugadorRival != null) Destroy(jugadorRival); 
            if (meuPersonatge != null) meuPersonatge.Guanyar(); 
        }
        else if (d[0] == "VICTORIA") 
        {
            // El rival ha arribat primer a les monedes
            if (meuPersonatge != null) meuPersonatge.Perdre();
        }
        else if (d[0] == "COIN") 
        {
            Vector2 posMoneda = new Vector2(P(d[1]), P(d[2]));
            DestruirMoneda(posMoneda);
        }
        else if (d[0] == "KILL_ENEM" && esServidor) 
        {
            Enemigo e = FindObjectOfType<Enemigo>();
            if (e != null) e.MorirPerXarxa();
        }
        else if (d[0] == "ENEM" && !esServidor) 
        {
            Enemigo e = FindObjectOfType<Enemigo>();
            if (e != null) 
            {
                e.posDestiXarxa = new Vector3(P(d[1]), P(d[2]), 0);
                e.GetComponent<SpriteRenderer>().flipX = bool.Parse(d[3]);
            }
        }
        else if (d[0] == "DRAGS" && !esServidor)
        {
            DragonFly[] dragons = FindObjectsOfType<DragonFly>();
            int idx = 1;
            for (int i = 0; i < dragons.Length; i++)
            {
                if (idx + 2 < d.Length)
                {
                    dragons[i].posDestiXarxa = new Vector3(P(d[idx]), P(d[idx+1]), 0);
                    dragons[i].scaleXDesti = P(d[idx+2]);
                    idx += 3;
                }
            }
        }
    }

    void CrearRival() 
    {
        jugadorRival = Instantiate(prefabJugador, Vector3.zero, Quaternion.identity);
        jugadorRival.GetComponent<ScriptPersonaje>().esLocal = false;
        
        Rigidbody2D rb = jugadorRival.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        
        jugadorRival.GetComponent<SpriteRenderer>().sortingOrder = 10;
    }

    System.Collections.IEnumerator ParpellejarRival() 
    {
        SpriteRenderer sr = jugadorRival.GetComponent<SpriteRenderer>();
        if (sr == null) yield break;
        
        for (int i = 0; i < 6; i++) 
        { 
            sr.enabled = !sr.enabled; 
            yield return new WaitForSeconds(0.1f); 
        }
        sr.enabled = true;
    }

    void DestruirMoneda(Vector2 p) 
    {
        GameObject[] llistaMonedes = GameObject.FindGameObjectsWithTag("Moneda");
        foreach (GameObject m in llistaMonedes) 
        {
            if (Vector2.Distance(m.transform.position, p) < 1f) 
            { 
                Destroy(m); 
                break; 
            }
        }
    }

    void OnDestroy() 
    { 
        if (driver.IsCreated) driver.Dispose(); 
        if (Instance == this) Instance = null;
    }

    // Per a altres scripts: posició amb punt decimal per enviar per xarxa
    public static string FormatarNumero(float v) => F(v);
}
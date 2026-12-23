using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MonedasManager : MonoBehaviour
{
    [Header("Monedas")]
    public GameObject prefabMoneda;
    public int cantidadMonedas = 4;
    public Vector2 limiteX = new Vector2(-10f, 10f);
    public Vector2 limiteY = new Vector2(-3f, 3f);

    [Header("Contador")]
    public TMP_Text textoMonedas;
    public int monedas = 0;

    [Header("Objectiu")]
    public int monedasParaGanar = 40;

    public bool activo = false;
    private int oleada = 0;
    private bool objetivoCumplido = false;

    void Start()
    {
        ActualizarTexto();

        // En mode un jugador no hi ha xarxa que ens activi: comencem directament.
        // Si es carrega una partida, el jugador substitueix aquestes monedes per les guardades.
        if (GestorXarxa.Instance == null) Activar();
    }

    public void Activar()
    {
        activo = true;
        GenerarMonedas();
    }

    void Update()
    {
        if (!activo) return;

        if (GameObject.FindGameObjectsWithTag("Moneda").Length == 0)
        {
            GenerarMonedas();
        }
    }

    void GenerarMonedas()
    {
        oleada++;

        // La llavor fa que els dos jugadors de xarxa tinguin les mateixes monedes. En acabar es recupera
        // l'estat anterior: si no, també es repetien igual a cada partida les boles de foc.
        Random.State estatAnterior = Random.state;
        Random.InitState(oleada * 12345);

        for (int i = 0; i < cantidadMonedas; i++)
        {
            float x = Random.Range(limiteX.x, limiteX.y);
            float y = Random.Range(limiteY.x, limiteY.y);
            Vector2 posicion = new Vector2(x, y);

            GameObject moneda = Instantiate(prefabMoneda, posicion, Quaternion.identity);
            moneda.tag = "Moneda";
            moneda.AddComponent<MonedaSimple>().manager = this;
        }

        Random.state = estatAnterior;
    }

    public void SumarMonedaLocal()
    {
        monedas++;
        ActualizarTexto();

        if (GameManager.Instance != null) GameManager.Instance.VerificarRecordMonedas(monedas);

        if (monedas >= monedasParaGanar && !objetivoCumplido)
        {
            objetivoCumplido = true;

            if (GestorXarxa.Instance != null)
            {
                // Multijugador: el primer a arribar guanya i el rival perd
                Debug.Log(monedasParaGanar + " monedes aconseguides! Has guanyat!");
                GestorXarxa.Instance.EnviarDades("VICTORIA|JO");
                ScriptPersonaje jugador = BuscarJugadorLocal();
                if (jugador != null) jugador.Guanyar();
            }
            else if (GameManager.Instance != null)
            {
                // Un jugador: desbloqueja el nivell següent (Level1 = índex 1, Level2 = índex 2)
                GameManager.Instance.DesbloquearSiguienteNivel(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }

    ScriptPersonaje BuscarJugadorLocal()
    {
        foreach (ScriptPersonaje p in FindObjectsOfType<ScriptPersonaje>())
        {
            if (p.esLocal) return p;
        }
        return null;
    }

    public void ActualizarTexto()
    {
        if (textoMonedas != null) textoMonedas.text = monedas.ToString();
    }
}

public class MonedaSimple : MonoBehaviour
{
    public MonedasManager manager;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            ScriptPersonaje sp = other.GetComponent<ScriptPersonaje>();
            if (sp != null && sp.esLocal)
            {
                if (manager != null) manager.SumarMonedaLocal();
                if (GestorXarxa.Instance != null)
                {
                    GestorXarxa.Instance.EnviarDades("COIN|" + GestorXarxa.FormatarNumero(transform.position.x) + "|" + GestorXarxa.FormatarNumero(transform.position.y));
                }
                Destroy(gameObject);
            }
        }
    }
}
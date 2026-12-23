using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class AuthManager : MonoBehaviour
{
    [Header("Referencias UI")]
    public TMP_InputField inputEmail;
    public TMP_InputField inputPassword;
    public TMP_Text textoMensaje; 

    [Header("Paneles")]
    public GameObject panelAuth; 
    public GameObject panelPrincipal; 
    public MenuManager menuManager; 

    public void BotonRegistrar()
    {
        if (!CamposValidos()) return;
        StartCoroutine(RutinaRegistro(inputEmail.text.Trim(), inputPassword.text));
    }

    public void BotonLogin()
    {
        if (!CamposValidos()) return;
        StartCoroutine(RutinaLogin(inputEmail.text.Trim(), inputPassword.text));
    }

    bool CamposValidos()
    {
        string email = inputEmail.text.Trim();
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(inputPassword.text))
        {
            textoMensaje.text = "Introduce el email y la contraseña.";
            return false;
        }
        if (!email.Contains("@") || email.StartsWith("@") || email.EndsWith("@"))
        {
            textoMensaje.text = "El email no es válido.";
            return false;
        }
        return true;
    }

    IEnumerator RutinaRegistro(string email, string pass)
    {
        WWWForm form = new WWWForm();
        form.AddField("email", email);
        form.AddField("password", pass);

        using UnityWebRequest www = UnityWebRequest.Post(ApiConfig.Url("registro.php"), form);
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            textoMensaje.text = "Error de conexión: " + www.error;
        }
        else
        {
            string respuesta = www.downloadHandler.text.Trim();
            if (respuesta == "Exito")
            {
                textoMensaje.text = "¡Registro completado! Ahora inicia sesión.";
            }
            else
            {
                textoMensaje.text = respuesta;
            }
        }
    }

    IEnumerator RutinaLogin(string email, string pass)
    {
        WWWForm form = new WWWForm();
        form.AddField("email", email);
        form.AddField("password", pass);

        using UnityWebRequest www = UnityWebRequest.Post(ApiConfig.Url("login.php"), form);
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            textoMensaje.text = "Error de conexión: " + www.error;
        }
        else
        {
            string respuesta = www.downloadHandler.text.Trim();
            string[] datos = respuesta.Split(',');

            // Resposta esperada: "Exito,<id>,<nivell>,<record>"
            if (datos[0] == "Exito" && datos.Length >= 4
                && int.TryParse(datos[1], out int id)
                && int.TryParse(datos[2], out int nivel)
                && int.TryParse(datos[3], out int record)
                && GameManager.Instance != null)
            {
                GameManager.Instance.usuarioId = id;
                GameManager.Instance.usuarioEmail = email;
                GameManager.Instance.nivelMaximoDesbloqueado = nivel;
                GameManager.Instance.maxMonedasRecord = record;

                PlayerPrefs.SetInt("NivelMaximoDesbloqueado", GameManager.Instance.nivelMaximoDesbloqueado);
                PlayerPrefs.SetInt("MaxMonedasRecord", GameManager.Instance.maxMonedasRecord);
                PlayerPrefs.Save();

                textoMensaje.text = "¡Login correcto!";
                
                panelAuth.SetActive(false);
                panelPrincipal.SetActive(true);

                menuManager.VerificarNivelesDesbloqueados(); 
            }
            else
            {
                textoMensaje.text = respuesta; 
            }
        }
    }
}
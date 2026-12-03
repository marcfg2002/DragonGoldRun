/// <summary>
/// Configuració del servidor web (API PHP + MySQL) en un sol lloc.
/// Per jugar contra un servidor remot, canvia només BaseUrl.
/// </summary>
public static class ApiConfig
{
    public const string BaseUrl = "http://localhost/juego_api/";

    public static string Url(string endpoint) => BaseUrl + endpoint;
}

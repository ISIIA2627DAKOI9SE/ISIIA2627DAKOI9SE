using AppForSEII.Web.API;
using Microsoft.Extensions.Configuration;

namespace AppForSEII.Web;

public class CompraModelo3DAPIClient : AppForSEIIAPIClient
{
    public CompraModelo3DAPIClient(IConfiguration configuration)
        : base(new HttpClient())
    {
        BaseUrl = configuration["AppForSEIIAPIClient_URL"]!
            .TrimEnd('/') + "/api/ComprasModelo3D/";
    }
}
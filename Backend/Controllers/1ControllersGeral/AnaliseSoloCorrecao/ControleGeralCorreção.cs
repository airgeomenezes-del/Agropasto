using Backend.Pagamentos.Filtros;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/correcao-solo")]  
    public class BaseControllerCorrecao : ControllerBase
    {
    }
}
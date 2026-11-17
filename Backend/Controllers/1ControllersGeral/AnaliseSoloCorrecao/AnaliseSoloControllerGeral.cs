using Backend.Pagamentos.Filtros;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/receberAnalise")]
    public class BaseController : ControllerBase
    {
    
    
    }
}

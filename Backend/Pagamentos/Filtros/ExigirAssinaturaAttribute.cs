
using Microsoft.AspNetCore.Mvc;

namespace Backend.Pagamentos.Filtros
{
    public class ExigirAssinaturaAttribute : TypeFilterAttribute
    {
        public ExigirAssinaturaAttribute()
            : base(typeof(ExigirAssinaturaFilter))
        {
        }
    }
}

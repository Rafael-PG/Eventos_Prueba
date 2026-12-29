using Microsoft.AspNetCore.Mvc;

namespace Eventos.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult Problema(int statusCode, string codigo, string titulo, string detalle)
    {
        var resultado = Problem(statusCode: statusCode, title: titulo, detail: detalle);

        if (resultado.Value is ProblemDetails problema)
            problema.Extensions["codigo"] = codigo;

        return resultado;
    }
}

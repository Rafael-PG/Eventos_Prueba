namespace Eventos.Application.Common;

public class Resultado<T>
{
    public bool Exitoso { get; private set; }
    public string Codigo { get; private set; } = CodigosResultado.Ok;
    public string Mensaje { get; private set; } = string.Empty;
    public T? Valor { get; private set; }

    public static Resultado<T> Ok(T valor, string mensaje = "") => new()
    {
        Exitoso = true,
        Codigo = CodigosResultado.Ok,
        Mensaje = mensaje,
        Valor = valor
    };

    public static Resultado<T> Error(string codigo, string mensaje) => new()
    {
        Exitoso = false,
        Codigo = codigo,
        Mensaje = mensaje
    };
}

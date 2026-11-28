namespace AutoTaller.Datos;

/// <summary>Nombres de los roles del sistema (evita escribir cadenas sueltas).</summary>
public static class Roles
{
    public const string Cliente = "Cliente";
    public const string Administrador = "Administrador";

    public static readonly string[] Todos = { Cliente, Administrador };
}

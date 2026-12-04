using Microsoft.Data.SqlClient;using Microsoft.Extensions.Configuration;using System.Data;using Vehiculo3CapasBM.Models;
namespace Vehiculo3CapasBM.Datos
{
    public class VehiculoRepositorio    {
        private readonly string _cadenaConexion;

        public VehiculoRepositorio(IConfiguration configuration)
        {
            _cadenaConexion = configuration.GetConnectionString("VehiculoConnection")
                ?? throw new InvalidOperationException("No se encontró la conexión");
        }

        private SqlConnection CrearConexion() => new(_cadenaConexion);

        private static Vehiculo LeerVehiculo(SqlDataReader lector) => new()
        {
            Id = lector.GetInt32(0),
            Placa = lector.GetString(1),
            Marca = lector.GetString(2),
            Modelo = lector.GetString(3),
            Anio = lector.GetInt32(4),
            Kilometraje = lector.GetInt32(5)
        };

        public static void AgreagarParametros(SqlCommand command, Vehiculo vehiculo)
        {
            command.Parameters.Add("@Placa", SqlDbType.NVarChar, 10).Value = vehiculo.Placa;
            command.Parameters.Add("@Marca", SqlDbType.NVarChar, 100).Value = vehiculo.Marca;
            command.Parameters.Add("@Modelo", SqlDbType.NVarChar, 100).Value = vehiculo.Modelo;
            command.Parameters.Add("@Anio", SqlDbType.Int).Value = vehiculo.Anio;
            command.Parameters.Add("@Kilometraje", SqlDbType.Int).Value = vehiculo.Kilometraje;
        }

        public List<Vehiculo> ObtenerVehiculos()
        {
            var vehiculos = new List<Vehiculo>();
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                "SELECT Id, Placa, Marca, Modelo, Anio, Kilometraje FROM dbo.Vehiculos ORDER BY Id",
                conexion);

            conexion.Open();
            using var lector = comando.ExecuteReader();
            while (lector.Read())
            {
                vehiculos.Add(LeerVehiculo(lector));
            }

            return vehiculos;
        }

        public Vehiculo? buscarporid(int id)
        {
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                "SELECT Id, Placa, Marca, Modelo, Anio, Kilometraje FROM dbo.Vehiculos WHERE Id = @Id",
                conexion);

            comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            conexion.Open();
            using var lector = comando.ExecuteReader();
            return lector.Read() ? LeerVehiculo(lector) : null;
        }

        public bool ExistePlaca(string placa, int exceptoId = 0)
        {
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                "SELECT COUNT(1) FROM dbo.Vehiculos WHERE Placa = @Placa AND Id <> @ExceptoId",
                conexion);

            comando.Parameters.Add("@Placa", SqlDbType.NVarChar, 10).Value = placa;
            comando.Parameters.Add("@ExceptoId", SqlDbType.Int).Value = exceptoId;

            conexion.Open();
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public bool ExisteKilometraje(int kilometraje, int exceptoId = 0)
        {
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                "SELECT COUNT(1) FROM dbo.Vehiculos WHERE Kilometraje = @Kilometraje AND Id <> @ExceptoId",
                conexion);

            comando.Parameters.Add("@Kilometraje", SqlDbType.Int).Value = kilometraje;
            comando.Parameters.Add("@ExceptoId", SqlDbType.Int).Value = exceptoId;

            conexion.Open();
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public void agregar(Vehiculo vehiculo)
        {
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                """
                INSERT INTO dbo.Vehiculos (Placa, Marca, Modelo, Anio, Kilometraje)
                OUTPUT INSERTED.Id
                VALUES (@Placa, @Marca, @Modelo, @Anio, @Kilometraje)
                """,
                conexion);

            AgreagarParametros(comando, vehiculo);

            conexion.Open();
            vehiculo.Id = Convert.ToInt32(comando.ExecuteScalar());
        }

        public bool actualizar(Vehiculo vehiculo)
        {
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                """
                UPDATE dbo.Vehiculos
                SET Placa = @Placa, Marca = @Marca, Modelo = @Modelo, Anio = @Anio, Kilometraje = @Kilometraje
                WHERE Id = @Id
                """,
                conexion);

            AgreagarParametros(comando, vehiculo);
            comando.Parameters.Add("@Id", SqlDbType.Int).Value = vehiculo.Id;

            conexion.Open();
            return comando.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(int id)
        {
            using var conexion = CrearConexion();
            using var comando = new SqlCommand(
                "DELETE FROM dbo.Vehiculos WHERE Id = @Id",
                conexion);

            comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            conexion.Open();
            return comando.ExecuteNonQuery() > 0;
        }
    }
}
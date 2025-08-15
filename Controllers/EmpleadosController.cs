using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using UsuarioApi.Models;

namespace UsuarioApi.Controllers
{
    [ApiController]
    [Route("api/empleados")]
    public class EmpleadosController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public EmpleadosController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult ObtenerEmpleados()
        {
            var empleados = new List<EmpleadoDTO>();

            string connStr = _configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string query = @"
                SELECT 
                    e.id AS IdEmpleado,
                    CONCAT(e.nombres, ' ', e.apellidos) AS NombreCompleto,
                    p.descripcionPuesto AS PuestoDescripcion,
                    p.id as Puesto,
                    ep.idJefe AS IdJefe
                FROM Empleados e
                INNER JOIN EmpleadosPuestos ep ON e.id = ep.idEmpleado
                INNER JOIN Puestos p ON ep.idPuesto = p.id
            ";

            using var cmd = new SqlCommand(query, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                empleados.Add(new EmpleadoDTO
                { 
                    IdEmpleado = reader.GetInt32(reader.GetOrdinal("IdEmpleado")),
                    NombreCompleto = reader.GetString(reader.GetOrdinal("NombreCompleto")),
                    Puesto = reader.GetInt32(reader.GetOrdinal("Puesto")),
                    PuestoDescripcion = reader.GetString(reader.GetOrdinal("PuestoDescripcion")),
                    IdJefe = reader.IsDBNull(reader.GetOrdinal("IdJefe"))
                                ? null
                                : reader.GetInt32(reader.GetOrdinal("IdJefe"))
                });
            }

            return Ok(empleados);
        }

        [HttpPost]
        public IActionResult CrearEmpleado([FromBody] EmpleadoDTO empleado)
        {
            if (empleado == null)
                return BadRequest(new { mensaje = "Datos del empleado son requeridos" });

            int puestoId = empleado.Puesto.Value;
            int? idJefe = empleado.IdJefe;

            string connStr = _configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string queryEmpleado = @"
                INSERT INTO Empleados (nombres, apellidos, estado)
                VALUES (@nombres, @apellidos, 1);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int nuevoId;
            using (var cmd = new SqlCommand(queryEmpleado, conn))
            {
                cmd.Parameters.AddWithValue("@nombres", empleado.Nombres ?? "");
                cmd.Parameters.AddWithValue("@apellidos", empleado.Apellidos ?? "");
                nuevoId = (int)cmd.ExecuteScalar();
            }

            string queryEmpleadoPuesto = @"
                INSERT INTO EmpleadosPuestos (idEmpleado, idPuesto, idJefe)
                VALUES (@idEmpleado, @idPuesto, @idJefe)";

            using (var cmd = new SqlCommand(queryEmpleadoPuesto, conn))
            {
                cmd.Parameters.AddWithValue("@idEmpleado", nuevoId);
                cmd.Parameters.AddWithValue("@idPuesto", puestoId);
                cmd.Parameters.AddWithValue("@idJefe", (object)idJefe ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }

            return Ok(new { mensaje = "Empleado creado", id = nuevoId });
        }

        [HttpGet("empleados/{id}")]
        public IActionResult ObtenerEmpleado(int id)
        {
            if (id <= 0)
                return BadRequest(new { mensaje = "Id de empleado no válido" });

            string connStr = _configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string query = @"
            SELECT e.id AS IdEmpleado,
                e.nombres AS Nombres,
                e.apellidos AS Apellidos,
                ep.idPuesto AS Puesto,
                ep.idJefe AS IdJefe
            FROM Empleados e
            INNER JOIN EmpleadosPuestos ep ON e.id = ep.idEmpleado
            WHERE e.id = @IdEmpleado AND e.estado = 1";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@IdEmpleado", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var empleado = new EmpleadoDTO
                {
                    IdEmpleado = reader.GetInt32(reader.GetOrdinal("IdEmpleado")),
                    Nombres = reader.GetString(reader.GetOrdinal("Nombres")),
                    Apellidos = reader.GetString(reader.GetOrdinal("Apellidos")),
                    Puesto = reader.GetInt32(reader.GetOrdinal("Puesto")),
                    IdJefe = reader.IsDBNull(reader.GetOrdinal("IdJefe"))
                                ? null
                                : reader.GetInt32(reader.GetOrdinal("IdJefe"))
                };

                return Ok(empleado);
            }
            else
            {
                return NotFound(new { mensaje = "Empleado no encontrado" });
            }
    
        }

        [HttpPut("{id}")]
        public IActionResult ActualizarEmpleado(int id, [FromBody] EmpleadoDTO empleado)
        {
            if (empleado == null)
                return BadRequest(new { mensaje = "Datos del empleado son requeridos" });

            // Validar Puesto
            if (!empleado.Puesto.HasValue || empleado.Puesto.Value <= 0)
                return BadRequest(new { mensaje = "El campo Puesto es requerido y debe ser un número válido" });

            int puestoId = empleado.Puesto.Value;
            int? idJefe = empleado.IdJefe;

            string connStr = _configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string queryEmpleado = @"
                UPDATE Empleados
                SET nombres = @nombres,
                    apellidos = @apellidos
                WHERE id = @idEmpleado";

            using (var cmd = new SqlCommand(queryEmpleado, conn))
            {
                cmd.Parameters.AddWithValue("@nombres", empleado.Nombres ?? "");
                cmd.Parameters.AddWithValue("@apellidos", empleado.Apellidos ?? "");
                cmd.Parameters.AddWithValue("@idEmpleado", id);

                int affected = cmd.ExecuteNonQuery();
                if (affected == 0)
                    return NotFound(new { mensaje = "Empleado no encontrado" });
            }

            string queryDelete = "DELETE FROM EmpleadosPuestos WHERE idEmpleado = @idEmpleado";
            using (var cmdDelete = new SqlCommand(queryDelete, conn))
            {
                cmdDelete.Parameters.AddWithValue("@idEmpleado", id);
                cmdDelete.ExecuteNonQuery();
            }

            string queryInsert = @"
                INSERT INTO EmpleadosPuestos (idEmpleado, idPuesto, idJefe)
                VALUES (@idEmpleado, @idPuesto, @idJefe)";
            using (var cmdInsert = new SqlCommand(queryInsert, conn))
            {
                cmdInsert.Parameters.AddWithValue("@idEmpleado", id);
                cmdInsert.Parameters.AddWithValue("@idPuesto", puestoId);
                cmdInsert.Parameters.AddWithValue("@idJefe", (object)idJefe ?? DBNull.Value);
                cmdInsert.ExecuteNonQuery();
            }

            return Ok(new { mensaje = "Empleado actualizado" });
        }

        [HttpDelete("{id}")]
        public IActionResult EliminarEmpleado(int id)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection") 
                            ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            using var transaction = conn.BeginTransaction(); // Iniciamos transacción

            try
            {
                string queryPuestos = "DELETE FROM EmpleadosPuestos WHERE idEmpleado = @idEmpleado";
                using (var cmdPuestos = new SqlCommand(queryPuestos, conn, transaction))
                {
                    cmdPuestos.Parameters.AddWithValue("@idEmpleado", id);
                    cmdPuestos.ExecuteNonQuery();
                }

                string queryEmpleado = "DELETE FROM Empleados WHERE id = @idEmpleado";
                using (var cmdEmpleado = new SqlCommand(queryEmpleado, conn, transaction))
                {
                    cmdEmpleado.Parameters.AddWithValue("@idEmpleado", id);
                    int affected = cmdEmpleado.ExecuteNonQuery();

                    if (affected == 0)
                    {
                        transaction.Rollback();
                        return NotFound(new { mensaje = "Empleado no encontrado" });
                    }
                }

                transaction.Commit();
                return Ok(new { mensaje = "Empleado eliminado correctamente" });
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return StatusCode(500, new { mensaje = "Error al eliminar empleado", error = ex.Message });
            }
        }

    }
}

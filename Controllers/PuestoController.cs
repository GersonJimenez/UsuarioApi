using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using UsuarioApi.Models;

namespace UsuarioApi.Controllers
{
    [ApiController]
    [Route("api/puestos")]
    public class PuestoController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public PuestoController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult ObtenerPuesto()
        {
            var puestos = new List<Puestos>();
            string connStr = _configuration.GetConnectionString("DefaultConnection")
                             ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string query = "SELECT * FROM Puestos";
            using var cmd = new SqlCommand(query, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                puestos.Add(new Puestos
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    DescripcionPuesto = reader.GetString(reader.GetOrdinal("descripcionPuesto")),
                    Estado = reader.GetInt32(reader.GetOrdinal("estado")),
                });
            }

            return Ok(puestos);
        }
        
        [HttpGet("/empleados/jefes")]
        public IActionResult ObtenerJefesPorPuesto(int? puestoId) 
        {
            var jefes = new List<EmpleadoDTO>();

            string connStr = _configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("Cadena de conexión no encontrada");

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string query = @"
                SELECT e.id AS IdEmpleado,
                    e.nombres + ' ' + e.apellidos AS NombreCompleto,
                    p.descripcionPuesto AS PuestoDescripcion,
                    ep.idJefe AS IdJefe
                FROM Empleados e
                INNER JOIN EmpleadosPuestos ep ON e.id = ep.idEmpleado
                INNER JOIN Puestos p ON ep.idPuesto = p.id
                WHERE (@PuestoId IS NULL OR ep.idPuesto <> @PuestoId)
                AND e.estado = 1
            ";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@PuestoId", puestoId.HasValue ? (object)puestoId.Value : DBNull.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                jefes.Add(new EmpleadoDTO
                {
                    IdEmpleado = reader.GetInt32(reader.GetOrdinal("IdEmpleado")),
                    NombreCompleto = reader.GetString(reader.GetOrdinal("NombreCompleto")),
                    PuestoDescripcion = reader.GetString(reader.GetOrdinal("PuestoDescripcion")),
                    IdJefe = reader.IsDBNull(reader.GetOrdinal("IdJefe")) ? null : reader.GetInt32(reader.GetOrdinal("IdJefe"))
                });
            }

            return Ok(jefes);
        }


      
        
    }
}

namespace UsuarioApi.Models
{
    public class Empleado
    {
        public int? Id { get; set; }
        public string? Nombres { get; set; }
        public string? Apellidos { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public int Puesto_Id { get; set; }
        public int Departamento_Id { get; set; }
        public DateTime Fecha_Contratacion { get; set; }
        public DateTime Fecha_Nacimiento { get; set; }
        public string? Dni { get; set; }
        public string? Observaciones { get; set; }
        public int Estado { get; set; }
    }
}

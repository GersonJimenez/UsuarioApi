namespace UsuarioApi.Models
{
    public class EmpleadoDTO
    {
        public int? IdEmpleado { get; set; }
        public string? NombreCompleto { get; set; }
        public string? Nombres { get; set; }
        public string? Apellidos { get; set; }
        public int? Puesto { get; set; }
        public string? PuestoDescripcion { get; set; }
        public int? IdJefe { get; set; }
    }
}

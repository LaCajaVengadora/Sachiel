namespace Sachiel.Models
{
    public class Producto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }

        public ICollection<DetalleVenta> Detalles { get; set; } = [];

        public override string ToString() => $"{Nombre} : {Precio.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-US"))}";
    }
}

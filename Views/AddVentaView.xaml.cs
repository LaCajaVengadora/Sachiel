using Sachiel.Models;
using Sachiel.Services;
using Sachiel.ViewModels;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Sachiel.Views
{
    public partial class AddVentaView : Window
    {
        private decimal _total = 0;
        private readonly VentaService _ventaService;
        private readonly ProductoService _productoService;
        private readonly ObservableCollection<ProductoVenta> _productosVenta = [];
        private ObservableCollection<Producto> _productosDisponibles = [];

        public AddVentaView(VentaService ventaService, ProductoService productoService)
        {
            InitializeComponent();
            SetScreenLocation();
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, SaveCommand_Executed));
            _ventaService = ventaService; _productoService = productoService;
            LoadInitialData();
        }

        private void SetScreenLocation()
        {
            var screen = SystemParameters.WorkArea;

            Width = screen.Width * 0.3846; Height = screen.Height;
            Left = screen.Left + screen.Width - Width; Top = screen.Top;
        }

        private void LoadInitialData()
        {
            dpDate.SelectedDate = App.Settings.LastDate?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
            cbLocal.ItemsSource = Enum.GetValues<Local>();
            cbLocal.SelectedItem = App.Settings.LastLocal;
            cbPago.ItemsSource = Enum.GetValues<Metodo>();
            txtDescuento.Text = "0";
            nudCantidad.Value = 1;

            _productosDisponibles = new ObservableCollection<Producto>(_productoService.GetProductos());
            cbProducto.ItemsSource = _productosDisponibles;
            dgProductos.ItemsSource = _productosVenta;
            SetCartEmpty();
        }
        private void AddVentaView_Loaded(object sender, RoutedEventArgs e) 
        {
            cbPago.Focus();
            Keyboard.Focus(cbPago);
        }


        private void SetCartEmpty(bool empty = true)
        {
            if (empty)
            {
                lEmpty.Visibility = Visibility.Visible;
                gDetalleVenta.Visibility = Visibility.Collapsed;
            }
            else
            {
                lEmpty.Visibility = Visibility.Collapsed;
                gDetalleVenta.Visibility = Visibility.Visible;
            }
        }

        private void cbPago_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbPago.SelectedItem is Metodo metodo && metodo == Metodo.Credito)
                chkCuotas.Visibility = Visibility.Visible;
            else
            {
                chkCuotas.IsChecked = false;
                chkCuotas.Visibility = Visibility.Collapsed;
            }
        }
        
        private void btnAgregarProducto_Click(object sender, RoutedEventArgs e)
        {
            if (cbProducto.SelectedItem is not Producto producto)
            {
                MessageBox.Show("Seleccione un producto", "Añadir producto", MessageBoxButton.OK, MessageBoxImage.Information); return;
            }
            int cantidad = nudCantidad.Value ?? 1;
            //if (int cantidad = nudCantidad.Value ?? 1;) { MessageBox.Show("Ingrese una cantidad válida."); return; }

            ProductoVenta productoVenta = new() {
                Producto = producto,
                Cantidad = cantidad
            };

            _productosVenta.Add(productoVenta);
            _productosDisponibles.Remove(producto);
            cbProducto.Focus();
            nudCantidad.Value = 1;
            RecalcularTotales();
            SetCartEmpty(false);
        }

        private void RecalcularTotales()
        {
            decimal subtotal = _productosVenta.Sum(p => p.Subtotal);

            if (subtotal < 0) subtotal = 0;
            decimal recargo = 0;
            if (chkCuotas.IsChecked == true) recargo = subtotal * 0.25m;
            
            decimal descuento = 0;
            decimal.TryParse(txtDescuento.Text, out descuento);

            _total = subtotal + recargo - descuento;


            lbSubtotal.Content = subtotal.ToString("C");
            lbDescuentoFinal.Content = descuento.ToString("C");
            lbRecargo.Content = recargo.ToString("C");
            lbTotal.Content = _total.ToString("C");
        }

        private void dataChanged(object sender, EventArgs e)
        {
            RecalcularTotales();
        }

        private void MenuEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dgProductos.SelectedItem is not ProductoVenta productoVenta)
            {
                MessageBox.Show("Seleccione un producto", "Eliminar producto", MessageBoxButton.OK, MessageBoxImage.Information); return;
            }

            Producto producto = productoVenta.Producto;
            int idx = _productosDisponibles
                .TakeWhile(p => string.Compare(p.Nombre, producto.Nombre, StringComparison.CurrentCultureIgnoreCase) < 0)
                .Count();
            _productosDisponibles.Insert(idx, producto);

            _productosVenta.Remove(productoVenta);

            SetCartEmpty(_productosVenta.Count == 0);
            RecalcularTotales();

        }

        private bool Validate()
        {
            if (dpDate.SelectedDate > DateTime.Today)
            {
                MessageBox.Show("Seleccione una fecha válida", "Guardar venta", MessageBoxButton.OK, MessageBoxImage.Information); return false;
            }
            if (cbLocal.SelectedItem is not Local)
            {
                MessageBox.Show("Seleccione un local", "Guardar venta", MessageBoxButton.OK, MessageBoxImage.Information); return false;
            }
            if (cbPago.SelectedItem is not Metodo)
            {
                MessageBox.Show("Seleccione un método de pago", "Guardar venta", MessageBoxButton.OK, MessageBoxImage.Information); return false;
            }

            if ((chkCuotas.IsChecked == true) && ((Metodo)cbPago.SelectedItem != Metodo.Credito))
            {
                MessageBox.Show("Ingrese nuevamente el método de pago", "Error", MessageBoxButton.OK, MessageBoxImage.Error); return false;
            }
            decimal descuento = 0;
            if ((!string.IsNullOrWhiteSpace(txtDescuento.Text) &&
                    (!decimal.TryParse(txtDescuento.Text, out descuento) || descuento < 0))
                || _total < 0)
            {
                MessageBox.Show("Ingrese un descuento válido", "Guardar venta", MessageBoxButton.OK, MessageBoxImage.Information); return false;
            }
            if (_productosVenta.Count == 0)
            {
                MessageBox.Show("Agrege al menos un producto", "Guardar venta", MessageBoxButton.OK, MessageBoxImage.Information); return false;
            }
            return true;
        }


        private void SaveCommand_Executed(object sender, ExecutedRoutedEventArgs e) { btnGuardar_Click(sender, e); }
        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validate()) return;
            decimal descuento; decimal.TryParse(txtDescuento.Text, out descuento);
            Venta venta = new()
            {
                Fecha = DateOnly.FromDateTime(dpDate.SelectedDate!.Value),
                Local = (Local)cbLocal.SelectedItem,
                MetodoPago = (Metodo)cbPago.SelectedItem,
                Cuotas = chkCuotas.IsChecked == true,
                Descuento = descuento,
                PrecioTotal = _total,
                Facturada = (Metodo)cbPago.SelectedItem == Metodo.Efectivo
            };

            bool added = _ventaService.AddVenta(venta, _productosVenta);
            if (added) {
                App.Settings.LastDate = venta.Fecha;
                App.Settings.LastLocal = venta.Local;

                App.Settings.Save();
            } else {
                MessageBox.Show("No se pudo registrar la venta", "Guardar venta", MessageBoxButton.OK, MessageBoxImage.Error); return;
            }
            Close();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            if (_productosVenta.Count > 0)
            {
                var result = MessageBox.Show(
                    "Se perderán los cambios realizados. ¿Desea salir?",
                    "Cancelar venta",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.No) return;
            }
            Close();
        }

    }
}

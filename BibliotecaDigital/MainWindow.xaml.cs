using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace BibliotecaDigital
{
    public partial class MainWindow : Window
    {
        #region Archivos de persistencia
        private const string ArchivoLibros = "Libros.json";
        private const string ArchivoUsuarios = "Usuarios.json";
        private const string ArchivoPrestamos = "Prestamos.json";
        #endregion

        #region Colecciones principales

        // Almacena los libros registrados
        public ObservableCollection<Libro> Libros { get; set; }

        //Almacena los usuarios registrados
        public ObservableCollection<Usuario> Usuarios { get; set; }

        // Lista de los préstamos activos realizados por los usuarios
        public ObservableCollection<Prestamo> Prestamos { get; set; }
        #endregion
        public MainWindow()
        {
            InitializeComponent();

            Libros = new ObservableCollection<Libro>();
            Usuarios = new ObservableCollection<Usuario>();
            Prestamos = new ObservableCollection<Prestamo>();

            // Se encarga de cargar el archivo Json
            CargarDatos();

            // Este foreach se encarga de eliminar los préstamos inválidos
            foreach (var p in Prestamos.Where(x => x.Libro.Prestado == false).ToList())
            {
                Prestamos.Remove(p);
            }

            // Enlace del DataGrid con las colecciones
            dgLibros.ItemsSource = Libros;
            dgUsuarios.ItemsSource = Usuarios;
            dgPrestamos.ItemsSource = Prestamos;

            // Botones de libro y usuario inicialmente deshabilitados
            bEliminarLibro.IsEnabled = false;
            bEliminarUsuario.IsEnabled = false; 
        }

        #region Eventos: Libros
        // Agrega un nuevo libro vacío a la colección y lo selecciona para su edición
        private void AgregarLibro_Click(object sender, RoutedEventArgs e)
        {
            Libros.Add(new Libro());
            dgLibros.SelectedIndex = Libros.Count - 1;
            dgLibros.Focus();
        }

        // Elimina el libro seleccionado en caso de no estar prestado
        private void EliminarLibro_Click(object sender, RoutedEventArgs e)
        {
            var libro = dgLibros.SelectedItem as Libro;
            if (libro == null)
            {
                MessageBox.Show("Debes seleccionar un libro para eliminar.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // En este if valida, si un libro está prestado no se puede eliminar
            if (libro.Prestado)
            {
                MessageBox.Show("No puedes eliminar un libro que está prestado.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else if (MessageBox.Show("¿Realmente desea eliminar el libro?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                Libros.Remove(libro);
            }

            GuardarDatos();
            bEliminarLibro.IsEnabled = false;
            #endregion
        }

        #region Eventos: Usuarios
        // Se agrega un nuevo usuario y lo selecciona para edición
        private void AgregarUsuario_Click(object sender, RoutedEventArgs e)
        {
            Usuarios.Add(new Usuario());
            dgUsuarios.SelectedIndex = Usuarios.Count - 1;
            dgUsuarios.Focus();
        }

        // Elimina al usuario seleccionado en caso de que no tenga préstamos activos
        private void EliminarUsuario_Click(object sender, RoutedEventArgs e)
        {
            var usuario = dgUsuarios.SelectedItem as Usuario;
            if (usuario == null)
            {
                MessageBox.Show("Debes seleccionar un usuario para eliminar.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Se encarga de evitar eliminar usuarios con préstamos 
            var tienePrestamos = Prestamos.Any(p => p.Usuario == usuario);
            if (tienePrestamos)
            {
                MessageBox.Show("No puedes eliminar un usuario con préstamos activos.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (MessageBox.Show("¿Realmente desea eliminar el usuario?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                Usuarios.Remove(usuario);
            }
            GuardarDatos();
            bEliminarUsuario.IsEnabled = false;
        }
        #endregion

        #region Eventos: Préstamos

        // Encargado de realizar un préstamo del libro seleccionado al usuario seleccionado
        private void Prestar_Click(object sender, RoutedEventArgs e)
        {
            var libro = dgLibros.SelectedItem as Libro;
            var usuario = dgUsuarios.SelectedItem as Usuario;
            if (libro == null || usuario == null)
            {
                MessageBox.Show("Debes seleccionar un libro y un usuario.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (string.IsNullOrWhiteSpace(libro.Titulo) || string.IsNullOrWhiteSpace(usuario.Nombre))
            {
                MessageBox.Show("No puedes prestar si el libro o usuario están vacíos", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (libro.Prestado)
            {
                MessageBox.Show("Este libro ya está prestado","Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Se marca como prestado
            libro.Prestado = true;
            Prestamos.Add(new Prestamo
            {
                Libro = libro,
                Usuario = usuario,
                FechaPrestamo = DateTime.Now
            });

            GuardarDatos();
            dgPrestamos.Items.Refresh();
            dgLibros.Items.Refresh();
        }

        // Se marca el préstamo como devuelto con el fin de liberar el libro
        private void Devolver_Click(object sender, RoutedEventArgs e)
        {
            var prestamo = dgPrestamos.SelectedItem as Prestamo;

            if (prestamo == null)
            {
                MessageBox.Show("Debes seleccionar un préstamo", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            prestamo.Libro.Prestado = false;
            Prestamos.Remove(prestamo);

            GuardarDatos();
            dgLibros.Items.Refresh();
            dgPrestamos.Items.Refresh();
        }
        #endregion

        #region Botones

        // Estos métodos se ejecutan cuando cambia la selección de su respectivo DataGrid
        private void dgLibros_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Se habilita solo cuando un libro está seleccionado
            bEliminarLibro.IsEnabled = dgLibros.SelectedItem != null;
        }

        private void dgUsuarios_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bEliminarUsuario.IsEnabled = dgUsuarios.SelectedItem != null;
        }
        private void dgLibros_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            // En caso de que la columna sea igual a prestado
            if (e.Column.Header.ToString() == "Prestado")
            {
                var libro = e.Row.Item as Libro;

                if (libro != null && !libro.Prestado)
                {
                    // Se encarga de buscar el préstamo al libro que está asociado
                    var prestamo = Prestamos.FirstOrDefault(p => p.Libro == libro);

                    if (prestamo != null)
                    {
                        Prestamos.Remove(prestamo);
                        GuardarDatos();
                    }

                    dgPrestamos.Items.Refresh();
                    dgLibros.Items.Refresh();
                }
            }
        }
        private void dgLibros_CurrentCellChanged(object sender, EventArgs e)
        {
            var libro = dgLibros.CurrentItem as Libro;
            if (libro == null) 
                return;

            if (!libro.Prestado)
            {
                var prestamo = Prestamos.FirstOrDefault(p => p.Libro == libro);
                if (prestamo != null)
                {
                    Prestamos.Remove(prestamo);
                    GuardarDatos();

                    dgPrestamos.Items.Refresh();
                    dgLibros.Items.Refresh();
                }
            }
        }
        #endregion

        #region Persistencia de los datos
        // Guarda la información en archivos locales .Json
        private void GuardarDatos()
        {
            File.WriteAllText(ArchivoLibros, JsonSerializer.Serialize(Libros));
            File.WriteAllText(ArchivoUsuarios, JsonSerializer.Serialize(Usuarios));
            File.WriteAllText(ArchivoPrestamos, JsonSerializer.Serialize(Prestamos));
        }

        // Carga la información de los archivos Json en caso de que existan
        private void CargarDatos()
        {
            if (File.Exists(ArchivoLibros)) Libros = JsonSerializer.Deserialize<ObservableCollection<Libro>>(File.ReadAllText(ArchivoLibros)) ?? new ObservableCollection<Libro>();
            if (File.Exists(ArchivoUsuarios)) Usuarios = JsonSerializer.Deserialize<ObservableCollection<Usuario>>(File.ReadAllText(ArchivoUsuarios)) ?? new ObservableCollection<Usuario>();
            if (File.Exists(ArchivoPrestamos)) Prestamos = JsonSerializer.Deserialize<ObservableCollection<Prestamo>>(File.ReadAllText(ArchivoPrestamos)) ?? new ObservableCollection<Prestamo>();

            // EN ESTA PARTE ES NECESARIO EL FOREACH DEBIDO A QUE REASOCIA LOS OBJETOS PARA QUE LIBRO Y USUARIO COINCIDAN CON LOS QUE SE HAN CARGADO
            foreach (var p in Prestamos)
            {
                p.Libro = Libros.FirstOrDefault(l => l.Titulo == p.Libro.Titulo && l.Autor == p.Libro.Autor);
                p.Usuario = Usuarios.FirstOrDefault(u => u.Nombre == p.Usuario.Nombre);
            }
        }
        #endregion
    }
}
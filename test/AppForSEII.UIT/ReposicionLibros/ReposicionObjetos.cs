namespace AppForSEII.UIT.ReposicionLibros
{
    // Objetos que representan lo que muestra cada pantalla. Los tests los comparan enteros con Assert.Equal.

    // Una fila de la tabla de la lista "Seleccionar libros para reponer" (paso 2 del flujo basico)
    public record LibroFila(string Titulo, string Autor, string Genero, DateOnly FechaLanzamiento, decimal Precio);

    // Una fila de la tabla de libros elegidos de la pantalla de datos (paso 5 del flujo basico)
    public record ReposicionItemFila(string Titulo, string Autor, decimal Precio, int Cantidad);

    // Los datos que hay escritos en el formulario de la reposicion (paso 5 del flujo basico)
    public record DatosReposicion(string Nombre, string Apellido1, string Apellido2,
        string Telefono, string MetodoPago, string Comentario);
}

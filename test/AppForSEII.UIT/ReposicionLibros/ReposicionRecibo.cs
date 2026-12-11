namespace AppForSEII.UIT.ReposicionLibros
{
    // Una linea de la tabla "libros repuestos" del recibo: titulo, autor y cantidad repuesta.
    // Es un record, por lo que dos lineas con los mismos valores son iguales (Assert.Equal).
    public record ReciboLibro(string Titulo, string Autor, int Cantidad);

    // Objeto completo que representa la pantalla de detalle (recibo) de una reposicion:
    // datos del usuario, metodo de pago, comentario, fecha, precio total y libros repuestos.
    // Los tests comparan el objeto entero con Assert.Equal en vez de comprobar atributo a atributo.
    public record ReposicionRecibo(string Nombre, string Apellidos, string Telefono,
        string MetodoPago, string Comentario, DateOnly Fecha, decimal PrecioTotal,
        IReadOnlyList<ReciboLibro> Libros)
    {
        // Un record no compara el contenido de las listas por defecto: lo hacemos aqui a mano
        // (todos los campos iguales y la lista de libros igual elemento a elemento y en el mismo orden).
        public virtual bool Equals(ReposicionRecibo? other)
            => other is not null
            && Nombre == other.Nombre
            && Apellidos == other.Apellidos
            && Telefono == other.Telefono
            && MetodoPago == other.MetodoPago
            && Comentario == other.Comentario
            && Fecha == other.Fecha
            && PrecioTotal == other.PrecioTotal
            && Libros.SequenceEqual(other.Libros);

        // Debe ser coherente con Equals: objetos iguales tienen el mismo hash
        public override int GetHashCode()
            => HashCode.Combine(Nombre, Apellidos, Telefono, MetodoPago, Comentario, Fecha, PrecioTotal, Libros.Count);

        // Texto que muestra xUnit cuando el Assert.Equal falla (esperado vs. obtenido)
        public override string ToString()
            => $"Recibo {{ {Nombre} | {Apellidos} | {Telefono} | {MetodoPago} | \"{Comentario}\" | {Fecha} | {PrecioTotal} | " +
               $"Libros: [{string.Join(", ", Libros)}] }}";
    }
}

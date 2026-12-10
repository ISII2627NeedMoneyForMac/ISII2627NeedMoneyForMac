using Microsoft.Data.SqlClient;

namespace AppForSEII.UIT.ReposicionLibros
{
    // Deja la base de datos en el estado que esperan los tests de Reposicion:
    // los 5 libros de prueba con stock 0 (son los unicos que aparecen en la lista) y el resto con stock.
    // Se ejecuta al empezar cada test, asi no importa el orden ni cuantas veces se repita la tanda.
    public static class ReposicionDbReset
    {
        // Misma base de datos que usa la API (ConnectionStrings:DefaultConnection de appsettings.json)
        private const string ConnectionString =
            "Server=localhost\\SQLEXPRESS;Database=AppForSEII_Web-26-27;Integrated Security=True;" +
            "Encrypt=True;TrustServerCertificate=True;Connect Timeout=30";

        private const string Script =
            "UPDATE Libros SET Stock = 10; " +
            "UPDATE Libros SET Stock = 0 " +
            "WHERE Titulo IN ('Dune','El hobbit','Frankenstein','Matilda','Clean Code');";

        public static void Reset()
        {
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = Script;
            command.ExecuteNonQuery();
        }
    }
}
using Microsoft.Data.SqlClient;

namespace AppForSEII.UIT.ReposicionLibros
{
    // Deja la base de datos en el estado que esperan los tests de Reposicion:
    // los 5 libros de prueba con stock 0 (son los unicos que aparecen en la lista de "libros para reponer")
    // y el resto con stock. Se ejecuta al empezar cada test (en el constructor de UCReponerLibros_UIT),
    // asi no importa el orden de los tests ni cuantas veces se repita la tanda:
    // UC2_2 y UC2_3 completan una reposicion y suben el stock de Matilda y Frankenstein.
    public static class ReposicionDbReset
    {
        // Misma base de datos que usa la API (ConnectionStrings:DefaultConnection de appsettings.json).
        // Si la base de datos tuviera otro nombre, hay que cambiarlo aqui.
        private const string ConnectionString =
            "Server=localhost\\SQLEXPRESS;Database=AppForSEII_Web-26-27;Integrated Security=True;" +
            "Encrypt=True;TrustServerCertificate=True;Connect Timeout=30";

        // Estado normal: 1) todos los libros con stock 10 (no aparecen en la lista de reponer)
        //                2) los 5 libros de prueba con stock 0 (los unicos que se pueden reponer)
        private const string ScriptNormal =
            "UPDATE Libros SET Stock = 10; " +
            "UPDATE Libros SET Stock = 0 " +
            "WHERE Titulo IN ('Dune','El hobbit','Frankenstein','Matilda','Clean Code');";

        // Estado "ningun libro para reponer" (flujo alternativo 0): todos los libros con stock
        private const string ScriptSinLibrosParaReponer = "UPDATE Libros SET Stock = 10;";

        // Estado normal de los tests (se llama desde el constructor de cada test)
        public static void Reset() => Execute(ScriptNormal);

        // Deja la BD sin ningun libro con stock 0 (para probar el mensaje de "no hay libros para reponer")
        public static void ResetSinLibrosParaReponer() => Execute(ScriptSinLibrosParaReponer);

        // Abre la conexion, ejecuta el script y la cierra (using libera los recursos)
        private static void Execute(string script)
        {
            using var connection = new SqlConnection(ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = script;
            command.ExecuteNonQuery();
        }
    }
}

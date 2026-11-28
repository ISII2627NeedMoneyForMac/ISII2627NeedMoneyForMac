using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AppForSEII.API.Models
{
    public class Reposicion
    {
        public Reposicion()
        {
            ReposicionItems = new List<ReposicionItem>();
        }

        public Reposicion(int id, DateTime fechaReposicion, decimal precioTotal, string? comentario)
        {
            Id = id;
            FechaReposicion = fechaReposicion;
            PrecioTotal = precioTotal;
            Comentario = comentario;
        }

        // recibe las relaciones y la lista de items, y calcula el precio total a partir de los items
        public Reposicion(DateTime fechaReposicion, ApplicationUser usuario, MetodoPago metodoPago,
            string? comentario, IList<ReposicionItem> reposicionItems)
        {
            PrecioTotal = reposicionItems.Sum(ri => ri.Libro.PrecioReposicion * ri.CantidadReposicion);
            FechaReposicion = fechaReposicion;
            Usuario = usuario;
            MetodoPago = metodoPago;
            Comentario = comentario;
            ReposicionItems = reposicionItems;
        }

        [Key]
        public int Id { get; set; }

        public DateTime FechaReposicion { get; set; }

        public decimal PrecioTotal { get; set; }

        [StringLength(500)]
        public string? Comentario { get; set; }

        public ApplicationUser? Usuario { get; set; }

        public MetodoPago MetodoPago { get; set; }

        public IList<ReposicionItem>? ReposicionItems { get; set; }
    }
}
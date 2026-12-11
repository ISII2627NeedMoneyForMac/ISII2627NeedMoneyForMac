UPDATE [dbo].[Libros] SET [Stock]=100 WHERE [Titulo] NOT IN (N'Dune', N'El hobbit', N'Frankenstein', N'Clean Code', N'Matilda')
UPDATE [dbo].[Libros] SET [Stock]=0 WHERE [Titulo] IN (N'Dune', N'El hobbit', N'Frankenstein', N'Clean Code', N'Matilda')

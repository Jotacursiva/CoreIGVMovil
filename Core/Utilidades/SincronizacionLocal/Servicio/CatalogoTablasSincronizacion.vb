Imports System.Linq
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.SincronizacionLocalModels

Namespace Logica

    Public Class CatalogoTablasSincronizacion
        Implements ICatalogoTablasSincronizacion

        Public Function ObtenerTablasActivas() As IReadOnlyList(Of DefinicionTablaSincronizacion) Implements ICatalogoTablasSincronizacion.ObtenerTablasActivas
            Dim catalogo As New List(Of DefinicionTablaSincronizacion) From {
                New DefinicionTablaSincronizacion With {
                    .Clave = "MA_PRODUCTOS",
                    .NombreAmigable = "Productos",
                    .TipoBaseOrigen = TipoBaseDatos.Principal,
                    .TipoBaseDestino = TipoBaseDatos.Local,
                    .TablaOrigen = "[VAD10].[dbo].[MA_PRODUCTOS]",
                    .TablaDestino = "[dbo].[MA_PRODUCTOS]",
                    .FiltroWhere = String.Empty,
                    .MantenerIdentity = True,
                    .UsarTruncate = True,
                    .TamanoLote = 2000,
                    .TimeoutSegundos = 300,
                    .Orden = 10,
                    .Activa = True
                },
                New DefinicionTablaSincronizacion With {
                    .Clave = "MA_DEPOPROD",
                    .NombreAmigable = "Existencias por Depósito",
                    .TipoBaseOrigen = TipoBaseDatos.Principal,
                    .TipoBaseDestino = TipoBaseDatos.Local,
                    .TablaOrigen = "[VAD10].[dbo].[MA_DEPOPROD]",
                    .TablaDestino = "[dbo].[MA_DEPOPROD]",
                    .FiltroWhere = String.Empty,
                    .MantenerIdentity = True,
                    .UsarTruncate = True,
                    .TamanoLote = 5000,
                    .TimeoutSegundos = 300,
                    .Orden = 20,
                    .Activa = True
                },
                 New DefinicionTablaSincronizacion With {
                    .Clave = "MA_CODIGOS",
                    .NombreAmigable = "Códigos alternos",
                    .TipoBaseOrigen = TipoBaseDatos.Principal,
                    .TipoBaseDestino = TipoBaseDatos.Local,
                    .TablaOrigen = "[VAD10].[dbo].[MA_CODIGOS]",
                    .TablaDestino = "[dbo].[MA_CODIGOS]",
                    .FiltroWhere = String.Empty,
                    .MantenerIdentity = True,
                    .UsarTruncate = True,
                    .TamanoLote = 5000,
                    .TimeoutSegundos = 300,
                    .Orden = 20,
                    .Activa = True
                }
            }

            Return catalogo.
                Where(Function(t) t IsNot Nothing AndAlso t.Activa).
                OrderBy(Function(t) t.Orden).
                ToList().
                AsReadOnly()
        End Function

    End Class

End Namespace
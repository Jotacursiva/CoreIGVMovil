Imports System.Threading
Imports System.Transactions
Imports CoreIGVMovil.AsignarUbicacionModels
Imports CoreIGVMovil.Core

Public Class AsignarUbicacionServicio
    Inherits ServicioBase
    Implements IAsignarUbicacionServicio
    Private ReadOnly _consultaSql As IAsignarUbicacionConsultaSql
    Public Sub New(FabricaConexion As IFabricaConexion,
                   ConsultaSql As IAsignarUbicacionConsultaSql)
        MyBase.New(FabricaConexion)
        _consultaSql = ConsultaSql
    End Sub

    Public Async Function ServicioBuscarDeposito(Datos As DatosBuscarDeposito, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito)) Implements IAsignarUbicacionServicio.ServicioBuscarDeposito
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                             Async Function(Conexion)
                                                 Return Await _consultaSql.ConsultaBuscarDeposito(Conexion, Nothing, Datos, Cts)
                                             End Function,
                                             Cts)
    End Function
    Public Async Function ServicioBuscarCodigo(Datos As DatosBuscarCodigo,
                                               Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IAsignarUbicacionServicio.ServicioBuscarCodigo
        Return Await ComenzarProcesoConsulta(
            TipoBaseDatos.Principal,
            Function(Conexion) _consultaSql.ConsultaBuscarCodigo(Conexion, Datos, Cts),
            Cts).ConfigureAwait(False)
    End Function
    Public Async Function ServicioBuscarUbicacionCodigo(Datos As DatosConsultarUbicacion, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion)) Implements IAsignarUbicacionServicio.ServicioBuscarUbicacionCodigo
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                             Async Function(Conexion)
                                                 Return Await _consultaSql.ConsultaBuscarUbicacionCodigo(Conexion, Nothing, Datos, cts)
                                             End Function,
                                             cts)


    End Function
    Public Async Function ServicioInsertarUbicacion(Datos As DatosGuardarUbicacionInventario,
                                                    Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionServicio.ServicioInsertarUbicacion

        If Datos Is Nothing Then
            Return ResultadoSql.Fallo("No se recibieron datos para registrar la ubicación y el inventario.")
        End If

        Return Await ComenzarProcesoTransaccion(
            TipoBaseDatos.Principal,
            Async Function(Conexion, Transaccion)

                ' 1. Verificamos que el inventario siga ABIERTO antes de modificar cualquier tabla
                Dim resultadoInventario = Await _consultaSql.ConsultaValidarInventarioAbierto(
                    Conexion,
                    Transaccion,
                    Datos.IdInventario,
                    Datos.CodigoDeposito,
                    Cts).ConfigureAwait(False)

                If Not resultadoInventario.Exitoso Then
                    Return resultadoInventario
                End If

                ' 2. Solo actualizamos ubicaciones si hay productos nuevos o reubicados en esta pasada
                If Datos.DatosUbicacion IsNot Nothing AndAlso Datos.DatosUbicacion.Any() Then
                    Dim resultadoUbicacion = Await _consultaSql.ConsultaInsertarUbicacion(
                        Conexion,
                        Transaccion,
                        Datos.DatosUbicacion,
                        Cts).ConfigureAwait(False)

                    If Not resultadoUbicacion.Exitoso Then
                        Return resultadoUbicacion
                    End If
                End If

                ' 3. Insertamos los conteos físicos en [VENTAS].[dbo].[INVENTARIO_CONTEO]
                Dim resultadoConteo = Await _consultaSql.ConsultaInsertarConteoInventario(
                    Conexion,
                    Transaccion,
                    Datos.DatosConteo,
                    Cts).ConfigureAwait(False)

                If Not resultadoConteo.Exitoso Then
                    ' Al salir con Fallo aquí, ServicioBase hace Rollback y DESHACE también el paso 2
                    Return resultadoConteo
                End If

                ' 4. Todos los pasos fueron exitosos -> ServicioBase hará CommitAsync()
                Return ResultadoSql.Exito()

            End Function,
            Cts).ConfigureAwait(False)

    End Function




End Class

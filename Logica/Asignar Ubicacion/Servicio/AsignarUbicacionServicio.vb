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
    Public Async Function ServicioBuscarCodigo(Datos As DatosBuscarCodigo, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IAsignarUbicacionServicio.ServicioBuscarCodigo
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                             Async Function(Conexion)
                                                 Return Await _consultaSql.ConsultaBuscarCodigo(Conexion, Nothing, Datos, cts)
                                             End Function,
                                             cts)

    End Function
    Public Async Function ServicioBuscarUbicacionCodigo(Datos As DatosConsultarUbicacion, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion)) Implements IAsignarUbicacionServicio.ServicioBuscarUbicacionCodigo
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                             Async Function(Conexion)
                                                 Return Await _consultaSql.ConsultaBuscarUbicacionCodigo(Conexion, Nothing, Datos, cts)
                                             End Function,
                                             cts)


    End Function
    Public Async Function ServicioInsertarUbicacion(Datos As IEnumerable(Of DatosInsertarUbicacionProducto), Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionServicio.ServicioInsertarUbicacion
        Return Await ComenzarProcesoTransaccion(TipoBaseDatos.Principal,
Async Function(Conexion, Transaccion)
    Return Await _consultaSql.ConsultaInsertarUbicacion(Conexion, Transaccion, Datos, Cts)
End Function, Cts)




    End Function

End Class

Imports CoreIGVMovil.Core
Imports CoreIGVMovil.AsignarUbicacionModels
Imports System.Threading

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
        Await GarantizarConexionAbierta(TipoBaseDatos.Principal, Cts)
        Return Await _consultaSql.ConsultaBuscarDeposito(_conn, _transaccion, Datos, Cts)
    End Function
    Public Async Function ServicioBuscarCodigo(Datos As DatosBuscarCodigo, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IAsignarUbicacionServicio.ServicioBuscarCodigo
        Await GarantizarConexionAbierta(TipoBaseDatos.Principal, cts)
        Return Await _consultaSql.ConsultaBuscarCodigo(_conn, _transaccion, Datos, cts)
    End Function
    Public Async Function ServicioBuscarUbicacionCodigo(Datos As DatosConsultarUbicacion, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion)) Implements IAsignarUbicacionServicio.ServicioBuscarUbicacionCodigo
        Await GarantizarConexionAbierta(TipoBaseDatos.Principal, cts)
        Return Await _consultaSql.ConsultaBuscarUbicacionCodigo(_conn, _transaccion, Datos, cts)

    End Function
    Public Function ServicioInsertarUbicacion(Datos As IEnumerable(Of DatosInsertarUbicacionProducto), Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionServicio.ServicioInsertarUbicacion

        Return ComenzarProcesoTransaccion(Async Function()
                                              Dim Resultado = Await _consultaSql.ConsultaInsertarUbicacion(_conn, _transaccion, Datos, Cts)
                                              Return Resultado

                                          End Function,
                                         TipoBaseDatos.Principal,
                                         Cts)
    End Function

End Class

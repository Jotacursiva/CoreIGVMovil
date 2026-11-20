Imports CoreIGVMovil.Core
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports System.Threading

Public Class ConsultorDeProductosServicio
    Inherits ServicioBase
    Implements IConsultorDeProductosServicio

    Private ReadOnly _consultaSql As IConsultorDeProductosConsultaSql
    Public Sub New(FabricaConexion As IFabricaConexion, ConsultaSql As IConsultorDeProductosConsultaSql)
        MyBase.New(FabricaConexion)
        _consultaSql = ConsultaSql
    End Sub

    Public Async Function ServicioConsultaBuscarCodigo(Datos As DatosBusquedaProducto, Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto))) Implements IConsultorDeProductosServicio.ServicioConsultaBuscarCodigo
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                             Async Function(Conexion)
                                                 Return Await _consultaSql.ConsultaBuscarCodigo(Conexion, Nothing, Datos, Cts)
                                             End Function,
                                             Cts)
    End Function

    Public Async Function ServicioInsertarActualizarUbicacion(Datos As DatosActualizarUbicacion, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IConsultorDeProductosServicio.ServicioInsertarActualizarUbicacion
        Return Await ComenzarProcesoTransaccion(TipoBaseDatos.Principal, Async Function(Conexion, Transaccion)
                                                                             Return Await _consultaSql.ConsultaInsertarActualizarUbicacion(Conexion, Transaccion, Datos, Cts)
                                                                         End Function,
                                                Cts)

    End Function

    Public Async Function ServicioActualizarFotoProducto(Datos As DatosGuardarFotoProducto, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IConsultorDeProductosServicio.ServicioActualizarFotoProducto
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                                Async Function(Conexion)
                                                    Return Await _consultaSql.ConsultaActualizarFotoProducto(Conexion, Nothing, Datos, Cts)
                                                End Function,
                                                Cts)
    End Function

    Public Async Function ServicioObtenerFotoProducto(CodigoProducto As String, Cts As CancellationToken) As Task(Of ResultadoSql(Of Byte())) Implements IConsultorDeProductosServicio.ServicioObtenerFotoProducto
        Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal,
                                             Async Function(Conexion)
                                                 Return Await _consultaSql.ConsultaObtenerFotoProducto(Conexion, Nothing, CodigoProducto, Cts)
                                             End Function,
                                             Cts)
    End Function




End Class


Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels

Namespace Logica



    Public Class InicioSesionServicio
        Inherits ServicioBase
        Implements IInicioSesionServicio
        Private ReadOnly _consultaSql As IInicioSesionConsultaSql
        Public Sub New(FabricaConexion As IFabricaConexion, ConsultaSql As IInicioSesionConsultaSql)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
        End Sub

        Public Async Function ServicioIniciarSesionClaveAsync(Datos As DatosLoginClave, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionServicio.ServicioIniciarSesionClaveAsync
            Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal, Async Function(Conexion)
                                                                              Return Await _consultaSql.ConsultaBuscarUsuarioPorLoginAsync(Conexion, Nothing, Datos.Usuario, Datos.VersionApp, Cts)
                                                                          End Function,
                                                 Cts)
        End Function

        Public Async Function ServicioIniciarSesionHuellaAsync(Datos As DatosLoginHuella, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionServicio.ServicioIniciarSesionHuellaAsync
            Return Await ComenzarProcesoConsulta(TipoBaseDatos.Principal, Async Function(Conexion)
                                                                              Return Await _consultaSql.ConsultaBuscarUsuarioPorHuellaAsync(Conexion, Nothing, Datos.TokenHash, Datos.IdDispositivo, Datos.VersionApp, Cts)
                                                                          End Function,
                                                 Cts)
        End Function

        Public Async Function ServicioActivarHuellaDispositivoAsync(Datos As DatosRegistrarHuella, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionServicio.ServicioActivarHuellaDispositivoAsync
            Return Await ComenzarProcesoTransaccion(TipoBaseDatos.Principal, Async Function(Conexion, Transaccion)
                                                                                 Return Await _consultaSql.ConsultaRegistrarSesionHuellaAsync(Conexion, Transaccion, Datos, Cts)


                                                                             End Function,
                                                    Cts)
        End Function

        Public Function ServicioRevocarHuellaDispositivoAsync(IdDispositivo As String, UsuarioIntentado As String, NombreDispositivo As String, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionServicio.ServicioRevocarHuellaDispositivoAsync
            Throw New NotImplementedException()
        End Function
    End Class



End Namespace


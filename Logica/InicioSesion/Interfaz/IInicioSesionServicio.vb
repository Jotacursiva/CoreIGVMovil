
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels

Namespace Logica


    Public Interface IInicioSesionServicio
        Function ServicioIniciarSesionClaveAsync(Datos As DatosLoginClave, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete))
        Function ServicioIniciarSesionHuellaAsync(Datos As DatosLoginHuella, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete))
        Function ServicioActivarHuellaDispositivoAsync(Datos As DatosRegistrarHuella, Cts As CancellationToken) As Task(Of ResultadoSql)
        Function ServicioRevocarHuellaDispositivoAsync(IdDispositivo As String, UsuarioIntentado As String, NombreDispositivo As String, Cts As CancellationToken) As Task(Of ResultadoSql)
        Sub ServicioCerrarSesion()
    End Interface


End Namespace

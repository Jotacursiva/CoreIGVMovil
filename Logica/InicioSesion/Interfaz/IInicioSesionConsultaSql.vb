Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels
Imports Microsoft.Data.SqlClient


Namespace Logica

    Public Interface IInicioSesionConsultaSql

        Function ConsultaBuscarUsuarioPorLoginAsync(Conn As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           Usuario As String,
                                                           VersionApp As Integer,
                                                           Plataforma As String,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete))
        Function ConsultaBuscarUsuarioPorHuellaAsync(Conn As SqlConnection,
                                                            Transaccion As SqlTransaction,
                                                            TokenHash() As Byte,
                                                            IdDispositivo As String,
                                                            VersionApp As Integer,
                                                            Plataforma As String,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete))
        Function ConsultaRegistrarSesionHuellaAsync(Conn As SqlConnection,
                                                    Transaccion As SqlTransaction,
                                                    Datos As DatosRegistrarHuella,
                                                    Cts As CancellationToken) As Task(Of ResultadoSql)
        Function ConsultaActualizarUltimoUsoHuellaAsync(Conn As SqlConnection,
                                                   Transaccion As SqlTransaction,
                                                   IdSesion As Long,
                                                   DiasVigencia As Integer,
                                                   Cts As CancellationToken) As Task(Of ResultadoSql)
        Function ConsultaRevocarHuellaDispositivoAsync(Conn As SqlConnection,
                                                       Transaccion As SqlTransaction,
                                                       IdDispositivo As String,
                                                       Cts As CancellationToken) As Task(Of ResultadoSql)
        Function ConsultaRegistrarAuditoriaAsync(Conn As SqlConnection,
                                                 Transaccion As SqlTransaction,
                                                 Datos As DatosAuditoriaAcceso,
                                                 Cts As CancellationToken) As Task(Of ResultadoSql)
        Function ConsultaActualizarUltimoAccesoAsync(Conn As SqlConnection,
                                                     Transaccion As SqlTransaction,
                                                     CodigoUsuario As String,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql)



    End Interface





End Namespace


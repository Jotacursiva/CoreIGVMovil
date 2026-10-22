Imports System.Data
Imports System.Threading
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.Core
Public MustInherit Class ServicioBase
    Implements IDisposable

    Private ReadOnly _fabricaConexion As IFabricaConexion

    Protected _conn As SqlConnection
    Protected _transaccion As SqlTransaction

    ' Variable para recordar en qué base de datos estamos conectados actualmente
    Private _tipoBaseActual As TipoBaseDatos? = Nothing

    Public Sub New(fabricaConexion As IFabricaConexion)
        _fabricaConexion = fabricaConexion
    End Sub

    Protected Async Function ComenzarProcesoTransaccion(Operacion As Func(Of Task(Of ResultadoSql)),
                                                TipoBaseDatos As TipoBaseDatos,
                                                Cts As CancellationToken) As Task(Of ResultadoSql)

        Dim OcurrioError As Boolean = False
        Dim MensajeError As String = String.Empty
        Dim ResultadoOperacion As ResultadoSql = Nothing

        Try
            Await IniciarTransaccion(TipoBaseDatos, Cts)

            ResultadoOperacion = Await Operacion().ConfigureAwait(False)

        Catch ex As Exception

            OcurrioError = True
            MensajeError = ex.Message
        End Try

        If OcurrioError Then
            Await CancelarTransaccion().ConfigureAwait(False)
            Return ResultadoSql.Fallo($"Error transaccional en el proceso: {MensajeError}")
        End If
        If ResultadoOperacion IsNot Nothing AndAlso ResultadoOperacion.Exitoso Then
            'Si todo salió perfecto, confirmamos a SQL y retornamos el éxito
            Await ConfirmarTransaccion().ConfigureAwait(False)
            Return ResultadoOperacion
        Else
            Await CancelarTransaccion().ConfigureAwait(False)
            Return ResultadoOperacion
        End If

    End Function



    Protected Async Function GarantizarConexionAbierta(tipoBase As TipoBaseDatos, Cts As CancellationToken) As Task
        ' 1. Si la conexión ya está abierta Y es exactamente la misma base de datos que pedimos, no hacemos nada (máximo rendimiento).
        If _conn IsNot Nothing AndAlso _conn.State = ConnectionState.Open AndAlso _tipoBaseActual = tipoBase Then
            Return
        End If

        ' 2. Si llegamos aquí, es porque la conexión estaba cerrada, o necesitamos CAMBIAR de base de datos.
        ' Por lo tanto, si hay una conexión vieja y abierta, la cerramos limpiamente.
        If _conn IsNot Nothing AndAlso _conn.State = ConnectionState.Open Then
            Await _conn.CloseAsync().ConfigureAwait(False)
            Await _conn.DisposeAsync().ConfigureAwait(False)
        End If

        ' 3. Fabricamos la nueva conexión, actualizamos nuestro rastreador y abrimos.
        _conn = _fabricaConexion.CrearConexion(tipoBase)
        _tipoBaseActual = tipoBase

        Await _conn.OpenAsync(Cts).ConfigureAwait(False)
    End Function

    Protected Async Function IniciarTransaccion(tipoBase As TipoBaseDatos, Cts As CancellationToken) As Task
        Await GarantizarConexionAbierta(tipoBase, Cts)
        _transaccion = Await _conn.BeginTransactionAsync(Cts).ConfigureAwait(False)
    End Function

    Protected Async Function ConfirmarTransaccion() As Task
        If _transaccion IsNot Nothing Then
            Await _transaccion.CommitAsync().ConfigureAwait(False)
            Await _transaccion.DisposeAsync().ConfigureAwait(False)
            _transaccion = Nothing
        End If
    End Function

    Protected Async Function CancelarTransaccion() As Task
        If _transaccion IsNot Nothing Then
            Try
                Await _transaccion.RollbackAsync().ConfigureAwait(False)
            Catch ex As Exception
                ' Falla silenciosa permitida en Rollback
            End Try
            Await _transaccion.DisposeAsync().ConfigureAwait(False)
            _transaccion = Nothing
        End If
    End Function


    Private disposedValue As Boolean
    Protected Overridable Sub Dispose(disposing As Boolean)
        If Not disposedValue Then
            If disposing Then
                ' Limpiamos la transacción
                If _transaccion IsNot Nothing Then
                    _transaccion.Dispose()
                    _transaccion = Nothing
                End If
                ' Limpiamos la conexión
                If _conn IsNot Nothing Then
                    _conn.Dispose()
                    _conn = Nothing
                End If
            End If
            disposedValue = True
        End If
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        Dispose(disposing:=True)
        ' ESTA ES LA LÍNEA QUE VISUAL STUDIO TE ESTÁ PIDIENDO (CA1816)
        GC.SuppressFinalize(Me)
    End Sub
End Class
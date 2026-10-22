
Namespace Core

    Public Class ResultadoSql(Of T)
        Public Property Exitoso As Boolean
        Public Property MensajeError As String
        Public Property Datos As T

        Public Shared Function Exito(Datos As T) As ResultadoSql(Of T)
            Return New ResultadoSql(Of T) With {
                .Exitoso = True,
                .MensajeError = String.Empty,
                .Datos = Datos
            }
        End Function

        Public Shared Function Fallo(Mensaje As String) As ResultadoSql(Of T)
            Return New ResultadoSql(Of T) With {
                .Exitoso = False,
                .MensajeError = Mensaje,
                .Datos = Nothing
            }
        End Function
    End Class

    Public Class ResultadoSql
        Public Property Exitoso As Boolean
        Public Property MensajeError As String

        Public Shared Function Exito() As ResultadoSql
            Return New ResultadoSql With {
                .Exitoso = True,
                .MensajeError = String.Empty
            }
        End Function

        Public Shared Function Fallo(Mensaje As String) As ResultadoSql
            Return New ResultadoSql With {
                .Exitoso = False,
                .MensajeError = Mensaje
            }
        End Function
    End Class


End Namespace



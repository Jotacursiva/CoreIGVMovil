Imports System.Security.Cryptography
Imports System.Text
Imports System.IO

Namespace Core
    Public Class ServicioSeguridad
        Implements IEncriptacionSql

        ' Claves para el cifrado AES. 
        ' IMPORTANTE: Reemplaza estos textos por unos propios y mantenlos en secreto.
        ' La clave debe tener exactamente 32 caracteres (256 bits) y el vector 16 caracteres (128 bits).
        Private ReadOnly _clave As Byte() = Encoding.UTF8.GetBytes("IGV")
        Private ReadOnly _vector As Byte() = Encoding.UTF8.GetBytes("IGV1234")

        Public Function EncriptarTexto(Clave As String) As String Implements IEncriptacionSql.EncriptarTexto
            If String.IsNullOrWhiteSpace(Clave) Then
                Return String.Empty
            End If

            Using aesAlg As Aes = Aes.Create()
                aesAlg.Key = _clave
                aesAlg.IV = _vector
                Dim encriptador = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV)

                Using ms As New MemoryStream()
                    Using cs As New CryptoStream(ms, encriptador, CryptoStreamMode.Write)
                        Using sw As New StreamWriter(cs)
                            sw.Write(Clave)
                        End Using
                        Return Convert.ToBase64String(ms.ToArray())
                    End Using
                End Using
            End Using
        End Function

        Public Function DesencriptarTexto(ClaveBase64 As String) As String Implements IEncriptacionSql.DesencriptarTexto
            If String.IsNullOrWhiteSpace(ClaveBase64) Then
                Return String.Empty
            End If

            Try
                Dim bytes = Convert.FromBase64String(ClaveBase64)

                Using aesAlg As Aes = Aes.Create()
                    aesAlg.Key = _clave
                    aesAlg.IV = _vector
                    Dim desencriptador = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV)

                    Using ms As New MemoryStream(bytes)
                        Using cs As New CryptoStream(ms, desencriptador, CryptoStreamMode.Read)
                            Using sr As New StreamReader(cs)
                                Return sr.ReadToEnd()
                            End Using
                        End Using
                    End Using
                End Using
            Catch ex As CryptographicException
                Throw New Exception("Seguridad comprometida: La clave de la base de datos no pudo ser desencriptada.")
            Catch ex As FormatException
                Throw New Exception("El formato de la clave encriptada es inválido o el archivo JSON está corrupto.")
            End Try
        End Function
    End Class
End Namespace
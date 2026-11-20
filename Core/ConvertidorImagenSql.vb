Imports System.Text

Namespace Core
    Public Class ConvertidorImagenSql
        Private Shared _proveedorRegistrado As Boolean = False

        Private Shared Sub AsegurarCodificacion1252()
            If Not _proveedorRegistrado Then
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
                _proveedorRegistrado = True
            End If
        End Sub

        ' Convierte JPEG estándar (teléfono) -> UTF-16LE / Windows-1252 (para guardar en c_FileImagen)
        Public Shared Function PrepararParaSqlLegacy(bytesJpegLimpios As Byte()) As Byte()
            If bytesJpegLimpios Is Nothing OrElse bytesJpegLimpios.Length = 0 Then
                Return Array.Empty(Of Byte)()
            End If

            AsegurarCodificacion1252()
            Dim enc1252 As Encoding = Encoding.GetEncoding(1252)

            Dim textoIntermedio As String = enc1252.GetString(bytesJpegLimpios)
            Return Encoding.Unicode.GetBytes(textoIntermedio)
        End Function

        ' Convierte UTF-16LE (leído desde c_FileImagen) -> JPEG estándar (para que Android lo dibuje y reduzca)
        Public Shared Function NormalizarDesdeSql(bytesDesdeSql As Byte()) As Byte()
            If bytesDesdeSql Is Nothing OrElse bytesDesdeSql.Length < 4 Then
                Return Array.Empty(Of Byte)()
            End If

            ' Si comienza con FF 00 D8 00, lo revertimos a JPEG limpio
            If bytesDesdeSql(0) = &HFF AndAlso bytesDesdeSql(1) = &H0 AndAlso
               bytesDesdeSql(2) = &HD8 AndAlso bytesDesdeSql(3) = &H0 Then

                AsegurarCodificacion1252()
                Dim enc1252 As Encoding = Encoding.GetEncoding(1252)

                Dim textoIntermedio As String = Encoding.Unicode.GetString(bytesDesdeSql)
                Return enc1252.GetBytes(textoIntermedio)
            End If

            ' Si ya viene como JPEG limpio (FF D8), lo devolvemos sin modificar
            Return bytesDesdeSql
        End Function
    End Class


End Namespace

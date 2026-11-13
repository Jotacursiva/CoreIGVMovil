

Namespace Core
    Public Module FiltroEscaneo
        Public Const ReglaQR As String = "(IGVQR$#)"

        Public Function ReglaDigitos() As Func(Of String, Boolean)

            Return Function(Codigo) Codigo.Length = 6 AndAlso Codigo.All(AddressOf Char.IsDigit)

        End Function

        Public ReadOnly Property ReglaUbicacionQr As Func(Of String, Boolean) =
            Function(Codigo) Not String.IsNullOrWhiteSpace(Codigo) AndAlso Codigo.StartsWith(ReglaQR)


    End Module




End Namespace


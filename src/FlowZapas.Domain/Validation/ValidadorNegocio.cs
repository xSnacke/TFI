using System.Net.Mail;
using System.Text.RegularExpressions;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Exceptions;

namespace FlowZapas.Domain.Validation;

public static class ValidadorNegocio
{
    private static readonly int[] MultiplicadoresCuit = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };
    private static readonly Regex RegexSoloTelChars = new(@"^[0-9+\-\s()]+$", RegexOptions.Compiled);
    private static readonly Regex RegexUsername = new(@"^[a-zA-Z0-9._\-]{3,50}$", RegexOptions.Compiled);

    public static string ValidarYFormatearCuit(string? cuit, string entidad = "el registro")
    {
        if (string.IsNullOrWhiteSpace(cuit))
            throw new DomainException($"El CUIT de {entidad} es obligatorio.");

        string limpio = cuit.Trim();
        if (limpio.Any(c => !char.IsDigit(c) && c != '-'))
            throw new DomainException($"El CUIT '{limpio}' contiene caracteres inválidos. Use solo números o formato XX-XXXXXXXX-X.");

        string digitos = new string(limpio.Where(char.IsDigit).ToArray());
        if (digitos.Length != 11)
            throw new DomainException($"El CUIT '{limpio}' debe tener exactamente 11 dígitos (ej: 30-71234567-1).");

        string prefijo = digitos.Substring(0, 2);
        string[] prefijosValidos = { "20", "23", "24", "27", "30", "33", "34" };
        if (!prefijosValidos.Contains(prefijo))
            throw new DomainException($"El prefijo '{prefijo}' del CUIT '{limpio}' no es válido en Argentina (válidos: 20, 23, 24, 27, 30, 33, 34).");

        int suma = 0;
        for (int i = 0; i < 10; i++)
            suma += (digitos[i] - '0') * MultiplicadoresCuit[i];

        int resto = 11 - (suma % 11);
        int dvEsperado = resto == 11 ? 0 : (resto == 10 ? 9 : resto);
        int dvReal = digitos[10] - '0';

        if (dvReal != dvEsperado)
            throw new DomainException($"El CUIT '{limpio}' no es válido (dígito verificador incorrecto; debería terminar en {dvEsperado}).");

        return $"{digitos.Substring(0, 2)}-{digitos.Substring(2, 8)}-{digitos.Substring(10, 1)}";
    }

    public static string ValidarYFormatearDniOCuit(string? valor, string entidad = "el cliente", bool obligatorio = true)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            if (obligatorio)
                throw new DomainException($"El DNI o CUIT de {entidad} es obligatorio.");
            return string.Empty;
        }

        string limpio = valor.Trim();
        if (limpio.Any(c => !char.IsDigit(c) && c != '-' && c != '.'))
            throw new DomainException($"El DNI/CUIT '{limpio}' solo puede contener números (y guiones si es CUIT).");

        string digitos = new string(limpio.Where(char.IsDigit).ToArray());

        if (digitos.Length == 7 || digitos.Length == 8)
        {
            if (digitos.All(c => c == '0'))
                throw new DomainException("El DNI no puede ser todo ceros.");
            return digitos;
        }

        if (digitos.Length == 11)
            return ValidarYFormatearCuit(limpio, entidad);

        throw new DomainException($"El DNI/CUIT '{limpio}' debe ser un DNI de 7 u 8 dígitos o un CUIT válido de 11 dígitos (XX-XXXXXXXX-X).");
    }

    public static string? ValidarTelefono(string? telefono, bool obligatorio = false)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            if (obligatorio)
                throw new DomainException("El número de teléfono es obligatorio.");
            return null;
        }

        string limpio = telefono.Trim();
        if (!RegexSoloTelChars.IsMatch(limpio))
            throw new DomainException($"El teléfono '{limpio}' contiene caracteres inválidos. Ingrese solo números, guiones o prefijo '+'.");

        int cantDigitos = limpio.Count(char.IsDigit);
        if (cantDigitos < 7 || cantDigitos > 15)
            throw new DomainException($"El teléfono '{limpio}' debe tener entre 7 y 15 dígitos (ej: 381-5551234).");

        return limpio;
    }

    public static string? ValidarEmail(string? email, bool obligatorio = false)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            if (obligatorio)
                throw new DomainException("El correo electrónico es obligatorio.");
            return null;
        }

        string limpio = email.Trim();
        try
        {
            var addr = new MailAddress(limpio);
            if (!addr.Address.Equals(limpio, StringComparison.OrdinalIgnoreCase) || !limpio.Contains('.'))
                throw new DomainException($"El correo electrónico '{limpio}' no tiene un formato válido.");
            return limpio;
        }
        catch (DomainException) { throw; }
        catch
        {
            throw new DomainException($"El correo electrónico '{limpio}' no tiene un formato válido.");
        }
    }

    public static string ValidarUsername(string? username)
    {
        string limpio = (username ?? "").Trim();
        if (!RegexUsername.IsMatch(limpio))
            throw new DomainException("El nombre de usuario debe tener entre 3 y 50 caracteres y solo puede usar letras, números, puntos, guiones o guión bajo (sin espacios).");
        return limpio;
    }

    public static void ValidarPassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new DomainException("La contraseña debe tener al menos 6 caracteres.");
    }

    public static void ValidarRangoFechas(DateTime? desde, DateTime? hasta)
    {
        if (desde.HasValue && hasta.HasValue && desde.Value.Date > hasta.Value.Date)
            throw new DomainException("La fecha 'Desde' no puede ser posterior a la fecha 'Hasta'.");
    }

    public static Domicilio? ValidarYNormalizarDomicilio(Domicilio? dom, bool obligatorio = false)
    {
        if (dom == null || dom.EstaVacio)
        {
            if (obligatorio)
                throw new DomainException("Debe completar el domicilio (al menos Calle, Número y Localidad).");
            return null;
        }

        if (string.IsNullOrWhiteSpace(dom.Calle))
            throw new DomainException("Si carga un domicilio, la Calle es obligatoria.");
        if (string.IsNullOrWhiteSpace(dom.Numero))
            throw new DomainException("Si carga un domicilio, el Número de calle es obligatorio (use 'S/N' si no posee).");
        if (string.IsNullOrWhiteSpace(dom.Localidad))
            throw new DomainException("Si carga un domicilio, la Localidad es obligatoria.");

        dom.Calle = dom.Calle.Trim();
        dom.Numero = dom.Numero.Trim();
        dom.PisoDepto = string.IsNullOrWhiteSpace(dom.PisoDepto) ? null : dom.PisoDepto.Trim();
        dom.Barrio = string.IsNullOrWhiteSpace(dom.Barrio) ? null : dom.Barrio.Trim();
        dom.Localidad = dom.Localidad.Trim();
        dom.Provincia = string.IsNullOrWhiteSpace(dom.Provincia) ? "Tucumán" : dom.Provincia.Trim();
        dom.CodigoPostal = string.IsNullOrWhiteSpace(dom.CodigoPostal) ? null : dom.CodigoPostal.Trim();

        if (dom.CodigoPostal != null && (dom.CodigoPostal.Length < 4 || dom.CodigoPostal.Length > 10))
            throw new DomainException("El código postal debe tener entre 4 y 10 caracteres.");

        return dom;
    }
}

const string digits = "0123456789ABCDEF";
const ulong maxMagnitude = int.MaxValue;

while (true)
{
    Console.Write("Исходная система счисления (2–16): ");
    string? input = Console.ReadLine();
    if (input is null)
        return;

    if (!int.TryParse(input, out int radix) || radix is < 2 or > 16)
    {
        Console.WriteLine("Введите целое основание от 2 до 16.");
        continue;
    }

    if (!ReadNumber("Первое число: ", radix, out ulong left, out bool leftNegative) ||
        !ReadNumber("Второе число: ", radix, out ulong right, out bool rightNegative))
        return;

    while (true)
    {
        Console.Write("Операция (+, -, *, /): ");
        string? operation = Console.ReadLine()?.Trim();
        if (operation is null)
            return;

        if (operation is not ("+" or "-" or "*" or "/"))
        {
            Console.WriteLine("Введите один из знаков: +, -, *, /.");
            continue;
        }

        if (operation == "/" && right == 0)
        {
            Console.WriteLine("Деление на ноль невозможно.");
            if (!ReadNumber("Второе число: ", radix, out right, out rightNegative))
                return;
            continue;
        }

        ulong signedLeft = ApplySign(left, leftNegative);
        ulong signedRight = ApplySign(right, rightNegative);
        ulong result = operation switch
        {
            "+" => Add(signedLeft, signedRight),
            "-" => Add(signedLeft, Negate(signedRight)),
            "*" => ApplySign(Multiply(left, right), leftNegative ^ rightNegative),
            _ => ApplySign(Divide(left, right), leftNegative ^ rightNegative)
        };

        bool negative = (result & (1UL << 63)) != 0;
        ulong magnitude = ApplySign(result, negative);
        string binary = FormatMagnitude(magnitude, 2);
        int width = binary.Length switch
        {
            <= 3 => 4,
            <= 7 => 8,
            <= 15 => 16,
            <= 31 => 32,
            _ => 64
        };

        Console.WriteLine($"прямой код: {(negative ? '1' : '0')}{binary.PadLeft(width - 1, '0')}");
        Console.WriteLine($"результат в исходной системе счисления: {(negative ? "-" : "")}{FormatMagnitude(magnitude, radix)}");
        return;
    }
}

bool ReadNumber(string prompt, int radix, out ulong magnitude, out bool negative)
{
    magnitude = 0;
    negative = false;
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine()?.Trim();
        if (input is null)
            return false;

        if (TryParseMagnitude(input, radix, out magnitude, out negative))
            return true;

        Console.WriteLine($"Введите целое число в системе с основанием {radix} с модулем до {maxMagnitude} (десятичное значение предела).");
    }
}

bool TryParseMagnitude(string input, int radix, out ulong magnitude, out bool negative)
{
    magnitude = 0;
    negative = input.StartsWith('-');
    int start = negative || input.StartsWith('+') ? 1 : 0;
    if (input.Length == start)
        return false;

    for (int index = start; index < input.Length; index++)
    {
        int digit = digits.IndexOf(char.ToUpperInvariant(input[index]));
        if (digit < 0 || digit >= radix)
            return false;

        magnitude = magnitude * (ulong)radix + (ulong)digit;
        if (magnitude > maxMagnitude)
            return false;
    }

    negative = negative && magnitude != 0;
    return true;
}

string FormatMagnitude(ulong magnitude, int radix)
{
    if (radix == 2)
        return Convert.ToString((long)magnitude, 2);

    var characters = new Stack<char>();
    do
    {
        characters.Push(digits[(int)(magnitude % (ulong)radix)]);
        magnitude /= (ulong)radix;
    } while (magnitude != 0);

    return new string(characters.ToArray());
}

static ulong Add(ulong left, ulong right)
{
    while (right != 0)
    {
        ulong carry = (left & right) << 1;
        left ^= right;
        right = carry;
    }

    return left;
}

// Инверсия даёт обратный код. Прибавление единицы даёт дополнительный код.
static ulong Negate(ulong value) => Add(~value, 1);

static ulong ApplySign(ulong magnitude, bool negative) =>
    negative ? Negate(magnitude) : magnitude;

static ulong Multiply(ulong left, ulong right)
{
    ulong product = 0;
    while (right != 0)
    {
        if ((right & 1) != 0)
            product = Add(product, left);

        left <<= 1;
        right >>= 1;
    }

    return product;
}

static ulong Divide(ulong dividend, ulong divisor)
{
    ulong quotient = 0;
    ulong remainder = 0;
    ulong negativeDivisor = Negate(divisor);

    // По одному разряду делимого за шаг, начиная со старшего.
    for (int bit = 30; bit >= 0; bit--)
    {
        remainder = (remainder << 1) | ((dividend >> bit) & 1);
        ulong difference = Add(remainder, negativeDivisor);
        if ((difference & (1UL << 63)) == 0)
        {
            remainder = difference;
            quotient |= 1UL << bit;
        }
    }

    return quotient;
}

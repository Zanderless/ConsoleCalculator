namespace ConsoleCalculator
{
    internal class Program
    {

        public enum TokenType
        {
            Number, Plus, Minus, Multiply, Divide
        }

        public readonly struct Token
        {
            public TokenType Type { get; }
            public string Lex { get; }
            public int Start { get; }
            public Token(TokenType type, string lex, int start)
            {
                Type = type;
                Lex = lex;
                Start = start;
            }
        }

        private static bool TryCreateLex(string input, out List<Token> tokens, out (int index, char ch)? error)
        {
            tokens = new();
            error = null;

            if (input.Length == 0)
            {
                error = (0, '\0');
                return false;
            }

            ReadOnlySpan<char> s = input.AsSpan();
            int index = 0;

            while (index < s.Length)
            {
                char c = s[index];

                if (char.IsWhiteSpace(c))
                {
                    index++;
                    continue;
                }

                switch (c)
                {
                    case '+':
                        tokens.Add(new Token(TokenType.Plus, "+", index));
                        index++;
                        continue;
                    case '-':
                        tokens.Add(new Token(TokenType.Minus, "-", index));
                        index++;
                        continue;
                    case '*' or 'x':
                        tokens.Add(new Token(TokenType.Multiply, "*", index));
                        index++;
                        continue;
                    case '/':
                        tokens.Add(new Token(TokenType.Divide, "/", index));
                        index++;
                        continue;
                }

                //If we're getting a decimal point at this point in the code, then we should throw an error as decimals are dealt with when adding numbers
                if (c == '.')
                {
                    error = (index, c);
                    return false;
                }

                if (char.IsDigit(c))
                {
                    int start = index;
                    bool seenDot = false;

                    while (index < s.Length)
                    {
                        char d = s[index];

                        if (char.IsDigit(d))
                        {
                            index++;
                            continue;
                        }
                        else if (d == '.')
                        {
                            if (seenDot)
                            {
                                error = (index, c);
                                return false;
                            }

                            seenDot = true;
                            index++;
                            continue;
                        }
                        else
                            break;
                    }

                    tokens.Add(new Token(TokenType.Number, input.Substring(start, index - start), start));
                    continue;
                }

                error = (index, c);
                return false;
            }

            return true;
        }

        public static bool TryValidate(ref List<Token> tokens, out string message)
        {
            message = "OK";

            if (tokens.Count == 0)
            {
                message = "Token list empty";
                return false;
            }

            int index = 0;
            List<int> elementsToDelete = new();

            while (index < tokens.Count)
            {
                bool unary = false;
                if (index < tokens.Count && (tokens[index].Type == TokenType.Plus || tokens[index].Type == TokenType.Minus))
                {
                    unary = tokens[index].Type == TokenType.Minus || tokens[index].Type == TokenType.Plus;
                    index++;
                }

                if (unary)
                {
                    if ((index >= tokens.Count || tokens[index].Type != TokenType.Number))
                    {
                        message = $"Expected Number at index {index}";
                        return false;
                    }
                    string signed = (tokens[index - 1].Type == TokenType.Plus ? "+" : "-") + tokens[index].Lex;
                    tokens[index] = new Token(TokenType.Number, signed, tokens[index].Start - 1);
                    elementsToDelete.Add(index - 1);

                    index++;
                }

                if (index >= tokens.Count || tokens[index].Type != TokenType.Number)
                {
                    message = "Expected a number after operator";
                    return false;
                }

                index++;

                if (index == tokens.Count)
                    break;

                if (tokens[index].Type != TokenType.Plus && tokens[index].Type != TokenType.Minus && tokens[index].Type != TokenType.Multiply && tokens[index].Type != TokenType.Divide)
                {
                    message = $"Expected '+' or '-' at index {tokens[index].Start}";
                    return false;
                }

                index++;
            }

            for (int i = elementsToDelete.Count - 1; i >= 0; i--)
                tokens.RemoveAt(elementsToDelete[i]);

            return true;
        }

        public static bool EvaluateInput(string input, out decimal result, out string message)
        {

            result = 0;
            message = "OK";

            if (!TryCreateLex(input, out var tokens, out var error))
            {
                message = $"Invalid character '{error!.Value.ch}' at index {error.Value.index}";
                return false;
            }

            if (!TryValidate(ref tokens, out var msg))
            {
                message = msg;
                return false;
            }

            bool solved = false;
            int index = 0;
            int highestOperatorIndex;

            while (!solved)
            {
                index = 0;
                highestOperatorIndex = -1;

                while (index < tokens.Count)
                {
                    if (tokens[index].Type == TokenType.Number)
                    {
                        index++;
                        continue;
                    }
                    else
                    {
                        if (highestOperatorIndex < 0)
                        {
                            highestOperatorIndex = index;
                            index++;
                            continue;
                        }
                        else
                        {
                            Token t = tokens[highestOperatorIndex];
                            if (t.Type != tokens[index].Type && ((t.Type == TokenType.Plus || t.Type == TokenType.Minus) && (tokens[index].Type == TokenType.Multiply || tokens[index].Type == TokenType.Divide)))
                                highestOperatorIndex = index;

                            index++;
                            continue;
                        }
                    }
                }

                if (highestOperatorIndex < 0)
                {
                    message = "We somehow did not get an operator";
                    return false;
                }

                //We do the math now

                Token token = tokens[highestOperatorIndex];
                decimal a = decimal.Parse(tokens[highestOperatorIndex - 1].Lex);
                decimal b = decimal.Parse(tokens[highestOperatorIndex + 1].Lex);
                decimal r = 0;

                switch (token.Type)
                {
                    case TokenType.Plus:
                        r = a + b;
                        break;
                    case TokenType.Minus:
                        r = a - b;
                        break;
                    case TokenType.Multiply:
                        r = a * b;
                        break;
                    case TokenType.Divide:
                        if (b == 0) { message = "Cannot divide by zero"; return false; }
                        r = a / b;
                        break;
                }

                tokens.RemoveRange(highestOperatorIndex, 2);
                tokens[highestOperatorIndex - 1] = new Token(TokenType.Number, r.ToString(), highestOperatorIndex - 1);

                if (tokens.Count == 1)
                {
                    solved = true;
                    result = decimal.Parse(tokens[0].Lex);
                }
            }

            return true;
        }

        static void Main(string[] args)
        {

            bool running = true;

            while (running)
            {
                Console.Clear();
                Console.WriteLine("Enter equation or type exit");
                Console.Write("Response: ");
                var input = Console.ReadLine();

                if (String.IsNullOrEmpty(input))
                    continue;

                if (!input.ToLower().Equals("exit"))
                {
                    if (!EvaluateInput(input, out var result, out var msg))
                    {
                        Console.WriteLine(msg);
                    }

                    Console.WriteLine("Result: " + result);
                    Console.WriteLine("Press Any Key to restart");
                    Console.ReadKey();
                }
                else
                    running = false;
            }
        }
    }
}

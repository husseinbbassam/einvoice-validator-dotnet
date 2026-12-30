using System.Text;
using EInvoiceExplainer.Cli;

// Invoices contain names from all over Europe, so do not depend on the console's default encoding.
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
return CommandLine.Run(args, Console.Out, Console.Error);

using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.MenuConsole.CommandRunner
{
    public interface ICommandRunner
    {
        Task RunAsync(string[] args);
    }
}

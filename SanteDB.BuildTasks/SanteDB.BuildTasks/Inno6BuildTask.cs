using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SanteDB.BuildTasks
{
    /// <summary>
    /// MSBuild task to create installer with InnoSetup 6 
    /// Based on original source code found here: https://github.com/loresoft/msbuildtasks/blob/master/Source/MSBuild.Community.Tasks/InnoSetup.cs
    /// </summary>
    /// <example>Create installer
    /// <code><![CDATA[
    ///     <InnoSetup 
    ///         ScriptFile="setup.iss"
    ///         OutputFileName="MySetup.exe"
    ///         OutputPath="C:\SetupDir"
    ///         Quiet="True"
    ///         Define="MyAppVersion=3.0;MyAppName=My App"/>
    /// ]]></code>
    /// </example>
    public class InnoSetup6 : ToolTask
    {
        #region Properties

        private bool m_quiet;
        private Dictionary<String, String> m_defines;

        /// <summary>
        /// Filename of Inno Setup script (.iss)
        /// </summary>
        /// <value>InnoSetup file, example: C:\Setup.iss</value>
        [Microsoft.Build.Framework.Required]
        public string? ScriptFile
        {
            get;
            set;
        }
        /// <summary>
        /// Specify output filename
        /// </summary>
        /// <value>Name for setup, examples: MySetup.exe</value>
        public string? OutputFileName
        {
            get;
            set;
        }

        /// <summary>
        /// Specify output path
        /// </summary>
        /// <value>Path for output setup, example: C:\Setups</value>
        public string? OutputPath
        {
            get;
            set;
        }

        /// <summary>
        /// Quiet compile
        /// </summary>
        /// <value>True o False</value>
        public string? Quiet
        {
            get
            {
                return this.m_quiet.ToString();
            }
            set
            {
                if (!Boolean.TryParse(value, out this.m_quiet))
                {
                    Log.LogError("Quiet flag must be a boolean");
                }
            }
        }

        /// <summary>
        /// A comma separated key value pair of the defines to pass to the inno setup script
        /// </summary>
        public string Defines
        {
            get => String.Join(";", this.m_defines.Select(o => $"{o.Key}={o.Value}"));
            set
            {
                if (value == null)
                {
                    this.m_defines = new Dictionary<String, String>();
                }
                else
                {
                    // parse the string
                    this.m_defines = value.Split(';').Select(o => o.Split('='))!.ToDictionary(
                        k => k[0],
                        v => v.Length == 1 ? String.Empty : v[1]
                    );
                }
            }
        }

        #endregion

        /// <summary>
        /// Returns the fully qualified path to the executable file.
        /// </summary>
        /// <returns>
        /// The fully qualified path to the executable file.
        /// </returns>
        protected override string GenerateFullPathToTool()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), string.Concat(@"Inno Setup 6\", this.ToolName));
        }

        /// <summary>
        /// Gets the name of the executable file to run.
        /// </summary>
        /// <value></value>
        /// <returns>The name of the executable file to run.</returns>
        protected override string ToolName
        {
            get { return "iscc.exe"; }
        }

        /// <summary>
        /// Logs the starting point of the run to all registered loggers.
        /// </summary>
        /// <param name="message">A descriptive message to provide loggers, usually the command line and switches.</param>
        protected override void LogToolCommand(string message)
        {
            Log.LogCommandLine(MessageImportance.Low, message);
        }

        /// <summary>
        /// Gets the <see cref="T:Microsoft.Build.Framework.MessageImportance"></see> with which to log errors.
        /// </summary>
        /// <value></value>
        /// <returns>The <see cref="T:Microsoft.Build.Framework.MessageImportance"></see> with which to log errors.</returns>
        protected override MessageImportance StandardOutputLoggingImportance
        {
            get { return MessageImportance.Normal; }
        }

        /// <summary>
        /// Returns a string value containing the command line arguments to pass directly to the executable file.
        /// </summary>
        /// <returns>
        /// A string value containing the command line arguments to pass directly to the executable file.
        /// </returns>
        protected override string GenerateCommandLineCommands()
        {
            CommandLineBuilder builder = new CommandLineBuilder();
            builder.AppendSwitch("\"" + this.ScriptFile + "\"");

            if (string.IsNullOrEmpty(this.OutputFileName) == false)
            {
                builder.AppendSwitch(string.Concat("/F", "\"" + this.OutputFileName + "\""));
            }

            if (string.IsNullOrEmpty(this.OutputPath) == false)
            {
                builder.AppendSwitch(string.Concat("/O", "\"" + this.OutputPath + "\""));
            }

            if (this.m_quiet)
            {
                builder.AppendSwitch("/Q");
            }

            if(this.m_defines.Any())
            {
                builder.AppendSwitch(String.Join(" ", this.m_defines.Select(o => $"/d\"{o.Key}={o.Value}")));
            }

            return builder.ToString();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public override bool Execute()
        {
            if (File.Exists(this.GenerateFullPathToTool()) == false)
            {
                Log.LogError("InnoSetup compiler can't be found");
                return false;
            }

            return base.Execute();
        }
    }
}

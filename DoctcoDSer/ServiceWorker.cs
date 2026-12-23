#region License
// Copyright (c) 2020 Davide Gironi
//
// Please refer to LICENSE file for licensing information.
#endregion

using DG.DoctcoD.Helpers;
using DG.DoctcoD.Model;
using NCrontab;
using System;
using System.Configuration;
using System.IO;
using System.Web.Script.Serialization;

namespace DG.DoctcoD.Service
{
    public partial class ServiceWorker
    {
        private log4net.ILog log = null;

        private bool runactions = false;

        private Mailer _mailer = null;

        private DoctcoDModel _doctcodModel = null;

        private DoctcoDSerLanguage language = new DoctcoDSerLanguage();
        private const string LanguageFilenamePrefix = "DoctcoDSer-";
        private string languageFolder = "lang";

        private readonly string tmpdir = "";
        private readonly string patientsDatadir = "";
        private readonly string patientsAttachmentsdir = "";
        private readonly bool doSecureDelete = false;

        private readonly string mailerSMTPhost = "";
        private readonly int mailerSMTPport = 587;
        private readonly string mailerSMTPfrom = "";
        private readonly string mailerSMTPusername = "";
        private readonly string mailerSMTPpassword = "";
        private readonly bool mailerSMTPenablessl = false;

        /// <summary>
        /// Language definitions
        /// </summary>
        private class DoctcoDSerLanguage
        {
            public string dateFormat = "yyyy/MM/dd";
            public string timeFormat = "HH:mm";
            public string sendAppointmentsReminderSubject = "Appointment reminder from Doctor Clinic";
            public string sendAppointmentsReminderBody = "Dear <b>%NAME%</b><br/><br/>This is a reminder that you have an appoinment with us on <b>%DATE%</b> at <b>%TIME%</b>.<br/><br/>Thank you,<br/><b>Doctor Clinic</b><br/><br/><br/><small>This message is a PRIVATE communication. This message and all attachments are a private communication and may be confidential or protected by privilege. If you are not the intended recipient, you are hereby notified that any disclosure, copying, distribution or use of the information contained in or attached to this message is strictly prohibited. Please notify the sender of the delivery error by replying to this message, and then delete it from your system. Thank you.</small>";
        }

        /// <summary>
        /// main service worker
        /// </summary>
        public ServiceWorker()
        {
            //set current working directory and load logger files
            Directory.SetCurrentDirectory(System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location));
            if (File.Exists("Config.log4net"))
                log4net.Config.XmlConfigurator.Configure(new FileInfo("Config.log4net"));
            else
                throw new Exception("Can not load log4net configuration file.");
            log = log4net.LogManager.GetLogger("MainLogger");

            //start message
            log.Info("Service is starting...");

            //load main configuration file
            ExeConfigurationFileMap configMap = new ExeConfigurationFileMap();
#if DEBUG
            string debugAppOutputDirectory = Path.GetFullPath(Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\DoctcoD\bin\Debug",
                new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).Name));
            string debugConfigFilename = Path.Combine(debugAppOutputDirectory, "DoctcoD.exe.config");
#endif
            if (File.Exists("DoctcoD.exe.config"))
                configMap.ExeConfigFilename = "DoctcoD.exe.config";
#if DEBUG
            else if (File.Exists(debugConfigFilename))
                configMap.ExeConfigFilename = debugConfigFilename;
#endif
            else
                throw new FileNotFoundException("Can not load DoctcoD.exe.config. Build DoctcoD or place the configuration file alongside the service.");
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(configMap, ConfigurationUserLevel.None);

            //set if run at startup enabled
#if DEBUG
            runactions = true;
#endif

            //load folder preferences
            string configDirectory = Path.GetDirectoryName(config.FilePath);
            tmpdir = Path.GetFullPath(Path.Combine(configDirectory, config.AppSettings.Settings["tmpdir"].Value));
            patientsDatadir = Path.GetFullPath(Path.Combine(configDirectory, config.AppSettings.Settings["patientsDatadir"].Value));
            patientsAttachmentsdir = Path.GetFullPath(Path.Combine(configDirectory, config.AppSettings.Settings["patientsAttachmentsdir"].Value));
            doSecureDelete = Convert.ToBoolean(config.AppSettings.Settings["doSecureDelete"].Value);

            //load mailer preferences
            mailerSMTPhost = config.AppSettings.Settings["mailerSMTPhost"].Value;
            mailerSMTPport = Convert.ToInt16(config.AppSettings.Settings["mailerSMTPport"].Value);
            mailerSMTPfrom = config.AppSettings.Settings["mailerSMTPfrom"].Value;
            mailerSMTPusername = config.AppSettings.Settings["mailerSMTPusername"].Value;
            mailerSMTPpassword = config.AppSettings.Settings["mailerSMTPpassword"].Value;
            mailerSMTPenablessl = Convert.ToBoolean(config.AppSettings.Settings["mailerSMTPenablessl"].Value);

            //set mailer
            _mailer = new Mailer(mailerSMTPhost, mailerSMTPport, mailerSMTPfrom, mailerSMTPusername, mailerSMTPpassword, mailerSMTPenablessl);

            //load language
            if (!String.IsNullOrEmpty(languageFolder + "\\" + LanguageFilenamePrefix + config.AppSettings.Settings["language"].Value + ".json"))
            {
                try
                {
                    string jsontext = null;
#if DEBUG
                    if (File.Exists(languageFolder + "\\" + LanguageFilenamePrefix + config.AppSettings.Settings["language"].Value + ".json"))
                        jsontext = File.ReadAllText(languageFolder + "\\" + LanguageFilenamePrefix + config.AppSettings.Settings["language"].Value + ".json");
                    else
                    {
                        string debugLanguageFilename = Path.Combine(debugAppOutputDirectory, languageFolder, LanguageFilenamePrefix + config.AppSettings.Settings["language"].Value + ".json");
                        if (File.Exists(debugLanguageFilename))
                            jsontext = File.ReadAllText(debugLanguageFilename);
                    }
#else
                    if (File.Exists(languageFolder + "\\" + LanguageFilenamePrefix + config.AppSettings.Settings["language"].Value + ".json"))
                        jsontext = File.ReadAllText(languageFolder + "\\" + LanguageFilenamePrefix + config.AppSettings.Settings["language"].Value + ".json");
#endif
                    language = new JavaScriptSerializer().Deserialize<DoctcoDSerLanguage>(jsontext);
                }
                catch { }
            }

            //load data model
            _doctcodModel = new DoctcoDModel();
            _doctcodModel.LanguageHelper.LoadFromFile(languageFolder + "\\" + language + ".json");

            //load services runner paramenters
            SendAppointmentsReminderLoad();
            PurgeAppointmentsLoad();
            CleanTmpdirLoad();
            CleanDataDirLoad();
        }

        /// <summary>
        /// Main worker method
        /// </summary>
        public void Do()
        {
            //run services runner paramenters
            SendAppointmentsReminderDo();
            PurgeAppointmentsDo();
            CleanTmpdirDo();
            CleanDataDirDo();

            //run actions after first startup
            if (!runactions)
                runactions = true;
        }

        /// <summary>
        /// Generic crontab runner
        /// </summary>
        /// <param name="wrokerAction"></param>
        /// <param name="workerEnabled"></param>
        /// <param name="workerCronTab"></param>
        /// <param name="workerNextOccurence"></param>
        private void DoCrontabRunner(Action wrokerAction, bool workerEnabled, string workerCronTab, ref DateTime workerNextOccurence)
        {
            if (workerEnabled)
            {
                if (workerNextOccurence < DateTime.Now || workerNextOccurence == null)
                {
                    CrontabSchedule c = CrontabSchedule.Parse(workerCronTab);
                    workerNextOccurence = c.GetNextOccurrence(DateTime.Now, DateTime.Now.AddYears(1));
                    if (runactions)
                        wrokerAction();
                }
            }
        }
    }
}

using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public static class DemoDocumentFactory
{
    public static DbcDocument CreateDemo()
    {
        var doc = new DbcDocument
        {
            Version = "1.0",
            Comment = "Sample DBC used by the DBCParser demo",
            BitTiming = new DbcBitTiming(500000, 1, 2)
        };

        doc.Nodes.Add(new DbcNode("ECU_Engine") { Comment = "发动机控制单元 · Powertrain" });
        doc.Nodes.Add(new DbcNode("ECU_Gateway") { Comment = "中央网关 · 转发整车 CAN 帧" });
        doc.Nodes.Add(new DbcNode("ECU_Body") { Comment = "车身控制模块 · Body Control" });
        doc.Nodes.Add(new DbcNode("ECU_Battery") { Comment = "电池管理系统 · BMS" });
        doc.Nodes.Add(new DbcNode("ECU_ADAS") { Comment = "智能驾驶域控制器 · ADAS" });
        doc.Nodes.Add(new DbcNode("Tester") { Comment = "诊断测试仪" });

        AddTable(doc, "OnOff", (0, "Off"), (1, "On"), (2, "Error"));
        AddTable(doc, "LampMode", (0, "Off"), (1, "Position"), (2, "LowBeam"), (3, "HighBeam"));
        AddTable(doc, "GearPosition", (0, "Park"), (1, "Reverse"), (2, "Neutral"), (3, "Drive"));

        doc.Messages.Add(CreateEngineStatus());
        doc.Messages.Add(CreateGatewayStatus());
        doc.Messages.Add(CreateBodyControl());
        doc.Messages.Add(CreateBatteryStatus());
        doc.Messages.Add(CreateAdasStatus());
        doc.Messages.Add(CreateThermalStatus());
        doc.Messages.Add(CreateChassisStatus());
        doc.Messages.Add(CreateDiagnosticResponse());

        doc.EnvironmentVariables.Add(new DbcEnvironmentVariable("AmbientTemp")
        {
            Type = DbcEnvironmentVariableType.Integer,
            Minimum = -40,
            Maximum = 125,
            Unit = "degC",
            InitialValue = 20,
            Index = 0,
            Access = DbcAccessType.ReadWrite,
            Comment = "车外环境温度输入。"
        });
        doc.EnvironmentVariables[0].AccessNodes.Add("ECU_Gateway");
        doc.EnvironmentVariables.Add(new DbcEnvironmentVariable("CabinTemp")
        {
            Type = DbcEnvironmentVariableType.Float,
            Minimum = -40,
            Maximum = 85,
            Unit = "degC",
            InitialValue = 22.5,
            Index = 1,
            Access = DbcAccessType.ReadWrite,
            Comment = "座舱温度设定值。"
        });
        doc.EnvironmentVariables[1].AccessNodes.Add("ECU_Body");
        doc.EnvironmentVariables[1].AccessNodes.Add("ECU_Gateway");

        var powertrain = new DbcSignalGroup(256, "Powertrain", 1);
        powertrain.Signals.AddRange(new[] { "EngineSpeed", "EngineTemp" });
        doc.SignalGroups.Add(powertrain);
        var batteryCore = new DbcSignalGroup(1024, "BatteryCore", 2);
        batteryCore.Signals.AddRange(new[] { "BatteryVoltage", "BatteryCurrent", "SOC" });
        doc.SignalGroups.Add(batteryCore);

        AddDefaultDefinitions(doc);
        doc.Attributes.Add("BusType", "CAN", isQuoted: true);

        // Extra demo attributes
        var diag = doc.FindMessage(2024);
        if (diag is not null)
        {
            diag.Attributes.Add("GenMsgSendType", "Event", isQuoted: true);
            diag.Attributes.Add("GenMsgDelayTime", "10");
        }

        var speed = doc.FindMessage(256)?.FindSignal("EngineSpeed");
        if (speed is not null)
            speed.Attributes.Add("GenSigSendType", "OnChange", isQuoted: true);

        return doc;
    }

    public static void AddDefaultDefinitions(DbcDocument doc)
    {
        foreach (var def in CreateDefaultDefinitions())
            doc.AttributeDefinitions.Add(def);
    }

    public static IReadOnlyList<DbcAttributeDefinition> CreateDefaultDefinitions()
    {
        var list = new List<DbcAttributeDefinition>();
        AddDefinition(list, "BusType", DbcAttributeObjectType.Network, DbcAttributeValueType.String, defaultValue: "CAN");
        AddDefinition(list, "GenMsgCycleTime", DbcAttributeObjectType.Message, DbcAttributeValueType.Integer, 0, 10000, "0");
        AddDefinition(list, "GenMsgSendType", DbcAttributeObjectType.Message, DbcAttributeValueType.Enum, defaultValue: "Cyclic",
            enumValues: new[] { "Cyclic", "Event", "IfActive", "NoMsgSendType" });
        AddDefinition(list, "GenMsgDelayTime", DbcAttributeObjectType.Message, DbcAttributeValueType.Integer, 0, 10000, "0");
        AddDefinition(list, "GenSigStartValue", DbcAttributeObjectType.Signal, DbcAttributeValueType.Float, 0, 1000000000, "0");
        AddDefinition(list, "GenSigSendType", DbcAttributeObjectType.Signal, DbcAttributeValueType.Enum, defaultValue: "NoSigSendType",
            enumValues: new[] { "Cyclic", "OnChange", "IfActive", "NoSigSendType" });
        AddDefinition(list, "DisplayFormat", DbcAttributeObjectType.Signal, DbcAttributeValueType.Enum, defaultValue: "Dec",
            enumValues: new[] { "Dec", "Hex", "Bin" });
        AddDefinition(list, "ValueTable", DbcAttributeObjectType.Signal, DbcAttributeValueType.String, defaultValue: string.Empty);
        return list;
    }

    public static void EnsureStandardDefinitions(DbcDocument doc)
    {
        foreach (var std in CreateDefaultDefinitions())
        {
            if (!doc.AttributeDefinitions.Any(d =>
                    string.Equals(d.Name, std.Name, StringComparison.OrdinalIgnoreCase)))
            {
                doc.AttributeDefinitions.Add(std);
            }
        }

        if (!doc.Attributes.TryGet("BusType", out _))
            doc.Attributes.Add("BusType", "CAN", isQuoted: true);
    }

    private static void AddTable(DbcDocument doc, string name, params (long, string)[] values)
    {
        var table = new DbcValueTable(name);
        foreach (var (value, label) in values)
            table.Values[value] = label;
        doc.ValueTables.Add(table);
    }

    private static void AddDefinition(
        IList<DbcAttributeDefinition> target,
        string name,
        DbcAttributeObjectType objectType,
        DbcAttributeValueType valueType,
        double? min = null,
        double? max = null,
        string? defaultValue = null,
        string[]? enumValues = null)
    {
        var def = new DbcAttributeDefinition(name, objectType, valueType)
        {
            Minimum = min,
            Maximum = max,
            DefaultValue = defaultValue
        };
        if (enumValues is not null)
            def.EnumValues.AddRange(enumValues);
        target.Add(def);
    }

    private static DbcSignal Sig(string name, int startBit, int length, Action<DbcSignal>? configure = null)
    {
        var signal = new DbcSignal(name) { StartBit = startBit, Length = length };
        configure?.Invoke(signal);
        return signal;
    }

    private static void SetDesc(DbcSignal signal, params (long, string)[] values)
    {
        foreach (var (value, label) in values)
            signal.ValueDescriptions[value] = label;
    }

    private static DbcMessage Message(uint id, string name, int dlc, string sender, string comment, double? cycle,
        IEnumerable<DbcSignal> signals, params string[] transmitters)
    {
        var message = new DbcMessage(id, name, dlc, sender) { Comment = comment };
        if (cycle is not null)
            message.Attributes.Add("GenMsgCycleTime", DbcInputValidator.FormatNumberFixed(cycle.Value));
        message.Transmitters.AddRange(transmitters);
        message.Signals.AddRange(signals);
        return message;
    }

    private static DbcMessage CreateEngineStatus()
    {
        var signals = new[]
        {
            Sig("EngineSpeed", 0, 16, s =>
            {
                s.Factor = 0.25;
                s.Minimum = 0;
                s.Maximum = 8000;
                s.Unit = "rpm";
                s.Receivers.AddRange(new[] { "ECU_Gateway", "Tester" });
                s.Comment = "发动机转速，曲轴位置传感器采集。";
                s.Attributes.Add("DisplayFormat", "Dec", isQuoted: true);
            }),
            Sig("EngineTemp", 16, 8, s =>
            {
                s.IsSigned = true;
                s.Offset = -40;
                s.Minimum = -40;
                s.Maximum = 215;
                s.Unit = "degC";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "冷却液温度，偏移 -40 °C。";
                SetDesc(s, (0, "Cold"), (70, "Warm"), (120, "Hot"));
            }),
            Sig("MuxId", 24, 8, s =>
            {
                s.MultiplexKind = DbcMultiplexKind.Multiplexor;
                s.Minimum = 0;
                s.Maximum = 255;
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "多路复用选择器：1 = 机油压力，2 = 节气门。";
                SetDesc(s, (1, "OilPressure"), (2, "ThrottlePosition"));
            }),
            Sig("OilPressure", 32, 16, s =>
            {
                s.MultiplexKind = DbcMultiplexKind.Multiplexed;
                s.MultiplexValue = 1;
                s.Factor = 0.1;
                s.Minimum = 0;
                s.Maximum = 1000;
                s.Unit = "kPa";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "机油压力（Mux = 1）。";
            }),
            Sig("ThrottlePos", 32, 8, s =>
            {
                s.MultiplexKind = DbcMultiplexKind.Multiplexed;
                s.MultiplexValue = 2;
                s.Factor = 0.4;
                s.Minimum = 0;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "节气门开度（Mux = 2），与 OilPressure 复用。";
            }),
            Sig("CoolantFlow", 48, 8, s =>
            {
                s.MultiplexKind = DbcMultiplexKind.Multiplexed;
                s.MultiplexValue = 1;
                s.Factor = 0.1;
                s.Minimum = 0;
                s.Maximum = 25.5;
                s.Unit = "L/min";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("EngineLoad", 56, 8, s =>
            {
                s.Factor = 0.392;
                s.Minimum = 0;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("ECU_Gateway");
            })
        };

        return Message(256, "EngineStatus", 8, "ECU_Engine", "Periodic engine status frame.", 100, signals,
            "ECU_Engine", "Tester");
    }

    private static DbcMessage CreateGatewayStatus()
    {
        var signals = new[]
        {
            Sig("Counter", 0, 8, s =>
            {
                s.Maximum = 255;
                s.Receivers.Add("ECU_Engine");
                s.Comment = "滚动计数器，每帧递增。";
            }),
            Sig("Voltage", 8, 32, s =>
            {
                s.Maximum = 20;
                s.Unit = "V";
                s.ValueType = DbcValueType.Float;
                s.Receivers.Add("ECU_Engine");
                s.Comment = "蓄电池供电电压，浮点值。";
            }),
            Sig("GatewayTemp", 40, 8, s =>
            {
                s.IsSigned = true;
                s.Offset = -40;
                s.Minimum = -40;
                s.Maximum = 215;
                s.Unit = "degC";
                s.Receivers.Add("ECU_Engine");
            }),
            Sig("WakeReason", 48, 4, s =>
            {
                s.Maximum = 15;
                s.Receivers.Add("ECU_Engine");
                SetDesc(s, (0, "Sleep"), (1, "CAN Bus"), (2, "LIN Bus"), (3, "KL15"));
            }),
            Sig("BusLoad", 52, 12, s =>
            {
                s.Factor = 0.1;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("Tester");
                s.Comment = "CAN 总线负载率。";
            })
        };
        return Message(512, "GatewayStatus", 8, "ECU_Gateway", "Gateway status backup frame.", 200, signals, "ECU_Gateway");
    }

    private static DbcMessage CreateBodyControl()
    {
        var signals = new[]
        {
            Sig("DoorLockState", 0, 2, s =>
            {
                s.Maximum = 3;
                s.Receivers.AddRange(new[] { "ECU_Gateway", "Tester" });
                SetDesc(s, (0, "Unlocked"), (1, "Locked"), (2, "Error"));
            }),
            Sig("DriverDoorOpen", 2, 1, s => { s.Maximum = 1; s.Receivers.Add("ECU_Gateway"); }),
            Sig("PassengerDoorOpen", 3, 1, s => { s.Maximum = 1; s.Receivers.Add("ECU_Gateway"); }),
            Sig("TrunkOpen", 4, 1, s => { s.Maximum = 1; s.Receivers.Add("ECU_Gateway"); }),
            Sig("HeadLamp", 8, 2, s =>
            {
                s.Maximum = 3;
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "Off"), (1, "Position"), (2, "Low Beam"), (3, "High Beam"));
            }),
            Sig("TurnSignal", 10, 2, s =>
            {
                s.Maximum = 3;
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "Off"), (1, "Left"), (2, "Right"), (3, "Hazard"));
            }),
            Sig("WiperSpeed", 12, 4, s => { s.Maximum = 15; s.Receivers.Add("ECU_Gateway"); }),
            Sig("AmbientLight", 16, 8, s =>
            {
                s.Maximum = 255;
                s.Unit = "lx";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "环境光强度。";
            }),
            Sig("WindowPosition", 24, 8, s =>
            {
                s.Factor = 0.392;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("Tester");
            }),
            Sig("MirrorHeating", 32, 1, s => { s.Maximum = 1; s.Receivers.Add("ECU_Gateway"); }),
            Sig("SeatHeaterLevel", 36, 2, s =>
            {
                s.Maximum = 3;
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "Off"), (1, "Low"), (2, "High"), (3, "Auto"));
            })
        };
        return Message(768, "BodyControl", 6, "ECU_Body", "车门、灯光与雨刮状态反馈。", 50, signals, "ECU_Body");
    }

    private static DbcMessage CreateBatteryStatus()
    {
        var signals = new[]
        {
            Sig("BatteryVoltage", 0, 12, s =>
            {
                s.Factor = 0.01;
                s.Maximum = 60;
                s.Unit = "V";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "电池包总电压。";
            }),
            Sig("BatteryCurrent", 12, 16, s =>
            {
                s.IsSigned = true;
                s.Factor = 0.05;
                s.Offset = -1000;
                s.Minimum = -1000;
                s.Maximum = 1000;
                s.Unit = "A";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "正值为放电，负值为充电。";
            }),
            Sig("SOC", 28, 8, s =>
            {
                s.Factor = 0.4;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "Empty"), (125, "Low"), (250, "Full"));
            }),
            Sig("SOH", 36, 8, s =>
            {
                s.Factor = 0.4;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "End of Life"), (200, "Good"), (250, "New"));
            }),
            Sig("PackTemp", 44, 8, s =>
            {
                s.IsSigned = true;
                s.Offset = -40;
                s.Minimum = -40;
                s.Maximum = 215;
                s.Unit = "degC";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("IsolationResistance", 52, 12, s =>
            {
                s.Maximum = 4095;
                s.Unit = "kΩ";
                s.Receivers.Add("Tester");
                s.Comment = "高压系统绝缘电阻。";
            })
        };
        return Message(1024, "BatteryStatus", 8, "ECU_Battery", "动力电池包实时状态。", 500, signals, "ECU_Battery");
    }

    private static DbcMessage CreateAdasStatus()
    {
        var signals = new[]
        {
            Sig("ObjectDistance", 0, 16, s =>
            {
                s.Factor = 0.05;
                s.Maximum = 3276.75;
                s.Unit = "m";
                s.Receivers.AddRange(new[] { "ECU_Gateway", "Tester" });
            }),
            Sig("RelativeSpeed", 16, 16, s =>
            {
                s.IsSigned = true;
                s.Factor = 0.01;
                s.Minimum = -327.68;
                s.Maximum = 327.67;
                s.Unit = "m/s";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("TTC", 32, 12, s =>
            {
                s.Factor = 0.05;
                s.Maximum = 204.75;
                s.Unit = "s";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "碰撞时间 Time-To-Collision。";
            }),
            Sig("LaneOffset", 44, 8, s =>
            {
                s.IsSigned = true;
                s.Factor = 0.02;
                s.Minimum = -2.56;
                s.Maximum = 2.54;
                s.Unit = "m";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("ACCState", 52, 2, s =>
            {
                s.Maximum = 3;
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "Off"), (1, "Standby"), (2, "Active"), (3, "Fault"));
            }),
            Sig("AEBState", 54, 2, s =>
            {
                s.Maximum = 3;
                s.Receivers.Add("Tester");
                SetDesc(s, (0, "Ready"), (1, "Warning"), (2, "Braking"), (3, "Fault"));
            }),
            Sig("ObjectCount", 56, 4, s => { s.Maximum = 15; s.Receivers.Add("ECU_Gateway"); }),
            Sig("SensorStatus", 60, 4, s =>
            {
                s.Maximum = 15;
                s.Receivers.Add("ECU_Gateway");
                SetDesc(s, (0, "OK"), (1, "Degraded"), (2, "Blocked"), (3, "Fault"));
            })
        };
        return Message(1280, "ADASStatus", 8, "ECU_ADAS", "前向毫米波雷达与摄像头融合目标状态。", 20, signals, "ECU_ADAS");
    }

    private static DbcMessage CreateThermalStatus()
    {
        var signals = new[]
        {
            Sig("CoolantTemp", 0, 8, s =>
            {
                s.IsSigned = true;
                s.Offset = -40;
                s.Minimum = -40;
                s.Maximum = 215;
                s.Unit = "degC";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("PumpDuty", 8, 8, s =>
            {
                s.Factor = 0.4;
                s.Maximum = 100;
                s.Unit = "%";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("FanSpeed", 16, 12, s =>
            {
                s.Maximum = 4095;
                s.Unit = "rpm";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("HeaterPower", 28, 4, s =>
            {
                s.Factor = 0.5;
                s.Maximum = 7.5;
                s.Unit = "kW";
                s.Receivers.Add("ECU_Gateway");
            })
        };
        return Message(1536, "ThermalStatus", 4, "ECU_Battery", "电池热管理回路状态。", 1000, signals, "ECU_Battery");
    }

    private static DbcMessage CreateChassisStatus()
    {
        var signals = new[]
        {
            Sig("SteeringAngle", 7, 16, s =>
            {
                s.ByteOrder = DbcByteOrder.BigEndian;
                s.IsSigned = true;
                s.Factor = 0.1;
                s.Minimum = -780;
                s.Maximum = 780;
                s.Unit = "deg";
                s.Receivers.Add("ECU_Gateway");
                s.Comment = "方向盘转角，Motorola 大端 sawtooth 布局。";
            }),
            Sig("SteeringTorque", 23, 12, s =>
            {
                s.ByteOrder = DbcByteOrder.BigEndian;
                s.Factor = 0.01;
                s.Maximum = 40.95;
                s.Unit = "Nm";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("YawRate", 39, 16, s =>
            {
                s.ByteOrder = DbcByteOrder.BigEndian;
                s.IsSigned = true;
                s.Factor = 0.01;
                s.Minimum = -327.68;
                s.Maximum = 327.67;
                s.Unit = "deg/s";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("LateralAccel", 55, 12, s =>
            {
                s.ByteOrder = DbcByteOrder.BigEndian;
                s.IsSigned = true;
                s.Factor = 0.01;
                s.Minimum = -20.48;
                s.Maximum = 20.47;
                s.Unit = "g";
                s.Receivers.Add("ECU_Gateway");
            }),
            Sig("BrakePressure", 59, 4, s =>
            {
                s.ByteOrder = DbcByteOrder.BigEndian;
                s.Factor = 0.1;
                s.Maximum = 1.5;
                s.Unit = "MPa";
                s.Receivers.Add("ECU_Gateway");
            })
        };
        return Message(1552, "ChassisStatus", 8, "ECU_ADAS", "线控转向与车身姿态（Motorola 大端示例）。", 10, signals, "ECU_ADAS");
    }

    private static DbcMessage CreateDiagnosticResponse()
    {
        var signals = new[]
        {
            Sig("PCI", 0, 8, s =>
            {
                s.Maximum = 255;
                s.Receivers.Add("Tester");
                s.Comment = "ISO-TP 协议控制信息。";
            }),
            Sig("SID", 8, 8, s =>
            {
                s.Maximum = 255;
                s.Receivers.Add("Tester");
                SetDesc(s, (98, "Read Data By Id"), (127, "Negative Response"));
            }),
            Sig("DID", 16, 16, s => { s.Maximum = 65535; s.Receivers.Add("Tester"); }),
            Sig("DataByte", 32, 32, s => { s.Maximum = 4294967295; s.Receivers.Add("Tester"); })
        };
        return Message(2024, "DiagnosticResponse", 8, "ECU_Gateway", "UDS 诊断响应帧（ISO-TP 单帧 / 多帧）。", 0, signals, "ECU_Gateway");
    }
}

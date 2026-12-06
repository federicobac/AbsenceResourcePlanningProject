import { useState } from "react";
import { AdminEmployees } from "@/components/AdminEmployees.tsx";
import { AdminGlobalRules } from "@/components/AdminGlobalRules.tsx";
import { AdminRulePresets } from "@/components/AdminRulePresets.tsx";
import { AdminHolidays } from "@/components/AdminHolidays.tsx";

type AdminTab = "employees" | "rules" | "presets" | "holidays";

export function AdminPage() {
    const [activeTab, setActiveTab] = useState<AdminTab>("employees");

    return (
        <section className="panel">
            <div className="section-heading">
                <div>
                    <h2>Administration</h2>
                    <p>Manage employees, working schedules, and organization-wide settings.</p>
                </div>
            </div>

            <div className="tabs" aria-label="Administration categories">
                <button
                    type="button"
                    className={activeTab === "employees" ? "active" : ""}
                    aria-pressed={activeTab === "employees"}
                    onClick={() => setActiveTab("employees")}
                >
                    Employees
                </button>
                <button
                    type="button"
                    className={activeTab === "rules" ? "active" : ""}
                    aria-pressed={activeTab === "rules"}
                    onClick={() => setActiveTab("rules")}
                >
                    Global rules
                </button>
                <button
                    type="button"
                    className={activeTab === "presets" ? "active" : ""}
                    aria-pressed={activeTab === "presets"}
                    onClick={() => setActiveTab("presets")}
                >
                    Rule presets
                </button>
                <button
                    type="button"
                    className={activeTab === "holidays" ? "active" : ""}
                    aria-pressed={activeTab === "holidays"}
                    onClick={() => setActiveTab("holidays")}
                >
                    Holidays
                </button>
            </div>

            {activeTab === "employees" && <AdminEmployees />}
            {activeTab === "rules" && <AdminGlobalRules />}
            {activeTab === "presets" && <AdminRulePresets />}
            {activeTab === "holidays" && <AdminHolidays />}
        </section>
    );
}

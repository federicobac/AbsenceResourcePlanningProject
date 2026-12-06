import { AdminEmployees } from "@/components/AdminEmployees.tsx";

export function AdminPage() {
    return (
        <section className="panel">
            <div className="section-heading">
                <div>
                    <h2>Administration</h2>
                    <p>Manage employees and working schedules.</p>
                </div>
            </div>

            <AdminEmployees />
        </section>
    );
}

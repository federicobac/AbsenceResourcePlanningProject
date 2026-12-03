
import {Link} from "react-router";
import {useAuth} from "@/AuthContext.tsx";
import {LogoutButton} from "@/components/LogoutButton.tsx";

export function App() {
    return (
        <section className="panel">
            <div className="section-heading">
                <div>
                    <h2>Dashboard</h2>
                    <p>
                        Holiday balances and shared calendar
                    </p>
                </div>
            </div>

            <p className="muted">
                Dashboard functionality will be implemented in FE.3.
            </p>
        </section>
    );
}

export default App;

# AutoResync — Customer Retention Actions Based on Business Intelligence

## 1. Overview
In AutoResync, **Retention Actions** bridge Business Intelligence (BI) analytics with concrete customer-retention decisions. Instead of creating a separate top-level module, management accesses Retention Actions directly from the **Retention Actions** button on the **Dashboard (Business Intelligence)** page (restricted by the `businessintelligence.view` RBAC permission).

---

## 2. How BI Identifies Retention Opportunities
AutoResync continuously analyzes operational records (Repair Jobs, Payments, Customer Feedback, and Complaints) to surface **BI-Identified Retention Candidates**:

| BI Signal / Finding | Detection Criteria in AutoResync | Recommended Retention Action |
|---|---|---|
| **Complaint / Low Satisfaction** | Customer has a logged complaint or rating ≤ 2★ in `CustomerFeedback` | **Customer Complaint Resolution** — Address unresolved concerns to prevent customer churn |
| **Inactive Customer (Churn Risk)** | Customer's most recent non-cancelled repair job was more than 90 days ago | **Customer Win-back Campaign** — Re-engage inactive customers with targeted outreach or promotions |
| **Frequent Returning Customer** | Customer has 3 or more completed repair jobs | **Customer Loyalty Rewards** — Reward loyal patrons via the Loyalty module (`Award Points`) |
| **Recent Completed Repair** | Customer has 1–2 completed repair jobs | **Post-Service Follow-up** — Check repair satisfaction and schedule upcoming maintenance |
| **Registered Lead Without Repair** | Active customer with 0 repair jobs recorded yet | **Preventive Maintenance Reminder** — Remind the customer to book an initial inspection or tune-up |

---

## 3. Supporting Modules That Execute Retention in AutoResync
AutoResync connects BI findings to existing operational workflows:
1. **Business Intelligence Dashboard** (`TenantDashboardPage`) — Monitors the 6 core BI graphs (*Sales Performance*, *Repair Jobs by Status*, *Branch Performance*, *Sales by Service Category*, *Mechanic Performance*, and *Customer Acquisition & Retention*) and launches **Retention Actions**.
2. **Inquiries Follow-Up** (`InquiriesPage` → *Log Follow-up*) — Tracks follow-up attempts, remarks, and next follow-up dates for prospective and returning customers.
3. **Loyalty Programs** (`LoyaltyPage` & `CustomersPage`) — Tracks each customer's loyalty points balance (`Loyalty Pts` column + *View Customer Points*) and lets staff award or redeem points.
4. **Feedback & Complaints** (`FeedbackPage`) — Captures customer ratings and tracks complaint resolution status.
5. **Audit Trail** (`TenantAuditLogs`) — Permanently records every retention action logged from the BI Dashboard (actor, timestamp, target customer, action type, BI finding, and management reason).

---

## 4. Workflow for Management
1. Open **Dashboard (Business Intelligence)** and review the KPIs and 6 BI graphs (filtered by Date Range, Branch, and Period).
2. Click **Retention Actions** in the Dashboard toolbar.
3. Review the **BI-Identified Retention Candidates** table and select a customer (this auto-fills the **BI Finding** and **Suggested Action**).
4. Enter the **Reason / Action Notes** explaining why the action is being taken based on the BI finding.
5. Click **Log Retention Action**. The action is immediately recorded in `TenantAuditLogs` and displayed in the **Logged Retention Actions History** table for accountability and review.

---

## 5. API Endpoints
All endpoints require authentication and the `businessintelligence.view` permission:
- `GET /api/reports/retention/candidates?branchId={id}` — Returns BI-analyzed retention candidates for authorized branches.
- `POST /api/reports/retention/actions` — Logs a documented retention action (`CustomerId`, `ActionType`, `BiFinding`, `ReasonAndNotes`) into `TenantAuditLogs`.
- `GET /api/reports/retention/history` — Returns recent logged retention actions.

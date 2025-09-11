set Timezone = 'Asia/Kolkata';

create user api_server with password 'npg_7Eslc5fONIam'

revoke all on database Wallet from api_server;

grant connect on database Wallet to api_server;
grant usage on schema public to api_server;

create table Accounts(
	Id int primary key,
	Email varchar(100),
	Password varchar(100),
    AllIncome numeric,
    AllExpense numeric,
    MonthIncome numeric,
    MonthExpense numeric,
    WeekIncome numeric,
    WeekExpense numeric,
    StartDate date,
	CreatedAt timestamp now() at time zone 'Asia/Kolkata',
	UpdatedAt timestamp now() at time zone 'Asia/Kolkata'
);
create index idx_accounts_email on Accounts(Email);

/*
    0: Income
    1: Expense
*/
create table Categories(
	Id serial primary key,
	AccountId int,
	Name varchar(100),
	Icon varchar(10),
	Type smallint,
	CreatedAt timestamp now() at time zone 'Asia/Kolkata',
	UpdatedAt timestamp now() at time zone 'Asia/Kolkata'
);
create index idx_categories_accountid_type_createdat on Categories(AccountId, CreatedAt, Type);
create unique index idx_categories_duplicate_check on Categories(AccountId, Icon, Type);


create table Transactions(
	Id serial primary key,
	AccountId int,
	CategoryId int,
	Description varchar(255),
	Amount numeric,
	CreatedAt timestamp now() at time zone 'Asia/Kolkata',
	UpdatedAt timestamp now() at time zone 'Asia/Kolkata'
);
create index idx_transactions_accountid_createdat on Transactions(AccountId, CreatedAt);
create index idx_transactions_accountid_categoryid_createdat on Transactions(AccountId, CategoryId, CreatedAt);

/*
    Errors:
        -1: Success

        0: Invalid credentials

        1: Category not found
        2: Category exists

        3: Transaction not found
*/

create or replace function create_user(in p_email varchar, in p_password varchar, out id int, out error smallint)
as $$
begin
    insert into Accounts(Id, Email, Password, AllIncome, AllExpense, MonthIncome, MonthExpense, WeekIncome, WeekExpense, StartDate) 
    values (1, p_email, p_password, 0, 0, 0, 0, 0, 0, now() at time zone 'Asia/Kolkata');
    error := -1;
end;
$$
language plpgsql security definer;

create or replace function add_category(in p_accountId int, in p_name varchar, in p_icon varchar, in p_type smallint, out error smallint)
as $$
begin
    if exists(select 1 from Categories where AccountId = p_accountId and Icon = p_icon and Type = p_type) then
        error := 2;
        return;
    end if;

    insert into Categories(AccountId, Name, Icon, Type) values (p_accountId, p_name, p_icon, p_type);
    error := -1;
end;
$$
language plpgsql security definer;

create or replace function update_category(in p_id int, in p_accountId int, in p_name varchar, in p_icon varchar, in p_type smallint, out error smallint)
as $$
begin
    if exists(select 1 from Categories where Id = p_id and AccountId = p_accountId for update) then
        if exists(select 1 from Categories where AccountId = p_accountId and Icon = p_icon and Type = p_type and Id != p_id) then
            error := 2;
            return;
        end if;
        update Categories set Name = p_name, Icon = p_icon, Type = p_type, UpdatedAt = now() at time zone 'Asia/Kolkata' where Id = p_id;
        error := -1;
        return;
    end if;
    error := 1;
end;
$$
language plpgsql security definer;

create or replace function delete_category(in p_id int, in p_accountId int, out error smallint)
as $$
begin
    if exists(select 1 from Categories where Id = p_id and AccountId = p_accountId for update) then
        delete from Categories where Id = p_id;
        delete from Transactions where CategoryId = p_id;
        error := -1;
        return;
    end if;
    error := 1;
end;
$$
language plpgsql security definer;

create or replace function add_transaction(in p_accountId int, in p_categoryId int, in p_description varchar, in p_amount numeric, in p_createdAt timestamp,
 out error smallint)
as $$
declare
    i_category_type smallint;
    i_current_month_start timestamp;
    i_current_week_start timestamp;
    i_account_updated_at timestamp;
    i_reset_month boolean := false;
    i_reset_week boolean := false;
begin
    if not exists(select 1 from Categories where Id = p_categoryId and AccountId = p_accountId) then
        error := 1;
        return;
    end if;

    select Type into i_category_type from Categories where Id = p_categoryId and AccountId = p_accountId;
    select UpdatedAt into i_account_updated_at from Accounts where Id = p_accountId;

    i_current_month_start := date_trunc('month', now() at time zone 'Asia/Kolkata');
    i_current_week_start := date_trunc('week', now() at time zone 'Asia/Kolkata');

    if i_account_updated_at < i_current_month_start then
        i_reset_month := true;
    end if;

    if i_account_updated_at < i_current_week_start then
        i_reset_week := true;
    end if;

    insert into Transactions(AccountId, CategoryId, Description, Amount, CreatedAt, UpdatedAt) 
    values (p_accountId, p_categoryId, p_description, p_amount, p_createdAt, p_createdAt);

    update Accounts set
        AllIncome = AllIncome + case when i_category_type = 0 then p_amount else 0 end,
        AllExpense = AllExpense + case when i_category_type = 1 then p_amount else 0 end,

        MonthIncome = case 
            when i_reset_month then case when i_category_type = 0 and p_createdAt >= i_current_month_start then p_amount else 0 end
            else MonthIncome + case when i_category_type = 0 and p_createdAt >= i_current_month_start then p_amount else 0 end
        end,
        MonthExpense = case 
            when i_reset_month then case when i_category_type = 1 and p_createdAt >= i_current_month_start then p_amount else 0 end
            else MonthExpense + case when i_category_type = 1 and p_createdAt >= i_current_month_start then p_amount else 0 end
        end,

        WeekIncome = case 
            when i_reset_week then case when i_category_type = 0 and p_createdAt >= i_current_week_start then p_amount else 0 end
            else WeekIncome + case when i_category_type = 0 and p_createdAt >= i_current_week_start then p_amount else 0 end
        end,
        WeekExpense = case 
            when i_reset_week then case when i_category_type = 1 and p_createdAt >= i_current_week_start then p_amount else 0 end
            else WeekExpense + case when i_category_type = 1 and p_createdAt >= i_current_week_start then p_amount else 0 end
        end,

        UpdatedAt = now() at time zone 'Asia/Kolkata'

    where Id = p_accountId;

    error := -1;
end;
$$
language plpgsql security definer;

create or replace function update_transaction(in p_id int, in p_accountId int, in p_categoryId int, in p_description varchar, in p_amount numeric, in p_createdAt timestamp, out error smallint)
as $$
declare
    i_old_amount numeric;
    i_old_createdAt timestamp;
    i_old_category_type smallint;
    i_new_category_type smallint;
    i_current_month_start timestamp;
    i_current_week_start timestamp;
    i_account_updated_at timestamp;
    i_reset_month boolean := false;
    i_reset_week boolean := false;
begin
    select t1.Amount, t1.CreatedAt, t2.Type into i_old_amount, i_old_createdAt, i_old_category_type
    from Transactions t1 join Categories t2 on t1.CategoryId = t2.Id where t1.Id = p_id and t1.AccountId = p_accountId for update;

    if not found then
        error := 3;
        return;
    end if;

    select Type into i_new_category_type from Categories where Id = p_categoryId and AccountId = p_accountId;
    if not found then
        error := 1;
        return;
    end if;

    select UpdatedAt into i_account_updated_at from Accounts where Id = p_accountId;

    i_current_month_start := date_trunc('month', now() at time zone 'Asia/Kolkata');
    i_current_week_start := date_trunc('week', now() at time zone 'Asia/Kolkata');

    if i_account_updated_at < i_current_month_start then
        i_reset_month := true;
    end if;

    if i_account_updated_at < i_current_week_start then
        i_reset_week := true;
    end if;

    update Transactions set CategoryId = p_categoryId, Description = p_description, Amount = p_amount, CreatedAt = p_createdAt, UpdatedAt = now() at time zone 'Asia/Kolkata' where Id = p_id;

    update Accounts
    set
        AllIncome = AllIncome
                    - case when i_old_category_type = 0 then i_old_amount else 0 end
                    + case when i_new_category_type = 0 then p_amount else 0 end,
        AllExpense = AllExpense
                     - case when i_old_category_type = 1 then i_old_amount else 0 end
                     + case when i_new_category_type = 1 then p_amount else 0 end,

        MonthIncome = case 
            when i_reset_month then case when i_new_category_type = 0 and p_createdAt >= i_current_month_start then p_amount else 0 end
            else MonthIncome 
                - case when i_old_category_type = 0 and i_old_createdAt >= i_current_month_start then i_old_amount else 0 end
                + case when i_new_category_type = 0 and p_createdAt >= i_current_month_start then p_amount else 0 end
        end,
        MonthExpense = case 
            when i_reset_month then case when i_new_category_type = 1 and p_createdAt >= i_current_month_start then p_amount else 0 end
            else MonthExpense 
                - case when i_old_category_type = 1 and i_old_createdAt >= i_current_month_start then i_old_amount else 0 end
                + case when i_new_category_type = 1 and p_createdAt >= i_current_month_start then p_amount else 0 end
        end,

        WeekIncome = case 
            when i_reset_week then case when i_new_category_type = 0 and p_createdAt >= i_current_week_start then p_amount else 0 end
            else WeekIncome 
                - case when i_old_category_type = 0 and i_old_createdAt >= i_current_week_start then i_old_amount else 0 end
                + case when i_new_category_type = 0 and p_createdAt >= i_current_week_start then p_amount else 0 end
        end,
        WeekExpense = case 
            when i_reset_week then case when i_new_category_type = 1 and p_createdAt >= i_current_week_start then p_amount else 0 end
            else WeekExpense 
                - case when i_old_category_type = 1 and i_old_createdAt >= i_current_week_start then i_old_amount else 0 end
                + case when i_new_category_type = 1 and p_createdAt >= i_current_week_start then p_amount else 0 end
        end,

        UpdatedAt = now() at time zone 'Asia/Kolkata'
    where Id = p_accountId;

    error := -1;
end;
$$
language plpgsql security definer;

create or replace function delete_transaction(in p_id int, in p_accountId int, out error smallint)
as $$
declare
    i_amount numeric;
    i_createdAt timestamp;
    i_category_type smallint;
begin
    select t1.Amount, t1.CreatedAt, t2.Type into i_amount, i_createdAt, i_category_type 
    from Transactions t1 join Categories t2 on t1.CategoryId = t2.Id
    where t1.Id = p_id and t1.AccountId = p_accountId for update;

    if not found then
        error := 3;
        return;
    end if;

    update Accounts set
        AllIncome = AllIncome - case when i_category_type = 0 then i_amount else 0 end,
        AllExpense = AllExpense - case when i_category_type = 1 then i_amount else 0 end,

        MonthIncome = MonthIncome - case
            when i_category_type = 0 and i_createdAt >= date_trunc('month', now() at time zone 'Asia/Kolkata')
            then i_amount
            else 0
        end,
        MonthExpense = MonthExpense - case
            when i_category_type = 1 and i_createdAt >= date_trunc('month', now() at time zone 'Asia/Kolkata')
            then i_amount
            else 0
        end,

        WeekIncome = WeekIncome - case
            when i_category_type = 0 and i_createdAt >= date_trunc('week', now() at time zone 'Asia/Kolkata')
            then i_amount
            else 0
        end,
        WeekExpense = WeekExpense - case
            when i_category_type = 1 and i_createdAt >= date_trunc('week', now() at time zone 'Asia/Kolkata')
            then i_amount
            else 0
        end,

        UpdatedAt = now() at time zone 'Asia/Kolkata'
    where Id = p_accountId;

    delete from Transactions where Id = p_id;

    error := -1;
end;
$$
language plpgsql security definer;

grant select on Accounts, Categories, Transactions to api_server;
grant execute on function create_user(varchar, varchar) to api_server;
grant execute on function add_category(int, varchar, varchar, smallint) to api_server;
grant execute on function update_category(int, int, varchar, varchar, smallint) to api_server;
grant execute on function delete_category(int, int) to api_server;
grant execute on function add_transaction(int, int, varchar, numeric, timestamp) to api_server;
grant execute on function update_transaction(int, int, int, varchar, numeric) to api_server;
grant execute on function delete_transaction(int, int) to api_server;

revoke insert, update, delete on Accounts, Categories, Transactions from api_server;
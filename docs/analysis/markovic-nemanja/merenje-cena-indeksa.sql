set jit=off;
create temp table t as select gen_random_uuid() id, g n from generate_series(1,1000) g;
create temp table u as select gen_random_uuid() id, g n from generate_series(1,5000) g;
create temp table p as select gen_random_uuid() id, u.id buyer, 'Tour'::varchar(20) etype, t.id eid, now() at_ from generate_series(1,100000) g join u on u.n=1+(g*7919)%5000 join t on t.n=1+(g/5000*37+g)%1000;
alter table p add primary key(id);
create temp table src as select gen_random_uuid() id,buyer,etype,eid,at_ from p limit 10000;
analyze;
create temp table r(k text, ms numeric);
do $$ declare s timestamptz; x record; b uuid; i int; begin
select id into b from u where n=1;
for i in 1..5 loop
 s:=clock_timestamp(); for x in select * from src loop insert into p values(x.id,x.buyer,x.etype,x.eid,x.at_); end loop;
 insert into r values('INSERT, bez indeksa',extract(epoch from clock_timestamp()-s)*1000/10000);
 delete from p where id in(select id from src);
end loop;
for i in 1..20 loop s:=clock_timestamp(); perform eid from p where buyer=b and etype='Tour'; insert into r values('novi SELECT, bez indeksa',extract(epoch from clock_timestamp()-s)*1000); end loop;
create index pidx on p(buyer,etype,eid);
for i in 1..5 loop
 s:=clock_timestamp(); for x in select * from src loop insert into p values(x.id,x.buyer,x.etype,x.eid,x.at_); end loop;
 insert into r values('INSERT, sa indeksom',extract(epoch from clock_timestamp()-s)*1000/10000);
 delete from p where id in(select id from src);
end loop;
for i in 1..20 loop s:=clock_timestamp(); perform eid from p where buyer=b and etype='Tour'; insert into r values('novi SELECT, sa indeksom',extract(epoch from clock_timestamp()-s)*1000); end loop;
end $$;
select k, round((percentile_cont(0.5) within group(order by ms))::numeric,4) medijana_ms from r group by k order by k;
select pg_size_pretty(pg_relation_size('p')) tabela, pg_size_pretty(pg_relation_size('pidx')) indeks;
